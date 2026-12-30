Imports System.Windows.Interop

Class MainWindow

    Private ReadOnly preferences As Settings = Settings.Load()
    Private WithEvents Engine As New LinkEngine

    Public Sub New()
        InitializeComponent()

        Engine.MinimizeTogether = preferences.MinimizeTogether
        Engine.RaiseTogether = preferences.RaiseTogether
        MinimizeBox.IsChecked = preferences.MinimizeTogether
        RaiseBox.IsChecked = preferences.RaiseTogether

        GroupList.ItemsSource = Engine.Groups
        Map.Groups = Engine.Groups
        ShowSelectionStatus()
    End Sub

    ' Pencereye her dönüşte liste ve tema güncellenir.
    Private Sub MainWindow_Activated(sender As Object, e As EventArgs) Handles Me.Activated
        ApplyTheme()
        RefreshWindows()
    End Sub

    Private Sub ApplyTheme()
        Dim dark = If(CType(Application.Current, Application).ApplyTheme(preferences.Theme), 1, 0)
        Dim ground = CType(FindResource("Ground"), SolidColorBrush).Color
        Dim caption = CInt(ground.R) Or (CInt(ground.G) << 8) Or (CInt(ground.B) << 16)   ' COLORREF: BGR
        Dim hWnd = New WindowInteropHelper(Me).Handle
        DwmSetWindowAttribute(hWnd, DWMWA_USE_IMMERSIVE_DARK_MODE, dark, 4)
        DwmSetWindowAttribute(hWnd, DWMWA_CAPTION_COLOR, caption, 4)

        Select Case preferences.Theme
            Case ThemeChoice.System : ThemeButton.Content = "Tema: Sistem"
            Case ThemeChoice.Light : ThemeButton.Content = "Tema: Açık"
            Case ThemeChoice.Dark : ThemeButton.Content = "Tema: Koyu"
        End Select
        Map.InvalidateVisual()
    End Sub

    Private Sub ThemeButton_Click(sender As Object, e As RoutedEventArgs) Handles ThemeButton.Click
        preferences.Theme = CType((preferences.Theme + 1) Mod 3, ThemeChoice)
        preferences.Save()
        ApplyTheme()
    End Sub

    Private Sub MainWindow_Closed(sender As Object, e As EventArgs) Handles Me.Closed
        Engine.Dispose()
        preferences.Save()
    End Sub

    Private Sub MainWindow_KeyDown(sender As Object, e As KeyEventArgs) Handles Me.KeyDown
        If e.Key = Key.F5 Then RefreshWindows()
    End Sub

    Private Sub RefreshButton_Click(sender As Object, e As RoutedEventArgs) Handles RefreshButton.Click
        RefreshWindows()
    End Sub

    Private Sub RefreshWindows()
        Dim linked = Engine.Groups.SelectMany(Function(g) g.Members).Select(Function(m) m.Item.Handle).ToHashSet()
        Dim current = GetOpenWindows().Where(Function(w) Not linked.Contains(w.Handle)).ToList()

        ' Değişmeyen listeyi yeniden kurmak kaydırma konumunu ve klavye odağını sıfırlar.
        Dim shown = WindowList.Items.Cast(Of WindowItem)()
        If Not current.Select(Function(w) (w.Handle, w.Title)).SequenceEqual(shown.Select(Function(w) (w.Handle, w.Title))) Then
            Dim selected = WindowList.SelectedItems.Cast(Of WindowItem)().Select(Function(w) w.Handle).ToHashSet()
            WindowList.ItemsSource = current
            For Each item In current.Where(Function(w) selected.Contains(w.Handle))
                WindowList.SelectedItems.Add(item)
            Next
        End If

        Map.OpenWindows = current
        UpdateMapSelection()
        EmptyText.Visibility = If(current.Count = 0, Visibility.Visible, Visibility.Collapsed)
        GroupsPanel.Visibility = If(Engine.Groups.Count = 0, Visibility.Collapsed, Visibility.Visible)
    End Sub

    Private Sub WindowList_SelectionChanged(sender As Object, e As SelectionChangedEventArgs) Handles WindowList.SelectionChanged
        LinkButton.IsEnabled = WindowList.SelectedItems.Count >= 2
        UpdateMapSelection()
        ShowSelectionStatus()
    End Sub

    Private Sub UpdateMapSelection()
        Map.SelectedWindows = WindowList.SelectedItems.Cast(Of WindowItem)().ToList()
        Map.InvalidateVisual()
    End Sub

    Private Sub ShowSelectionStatus()
        Select Case WindowList.SelectedItems.Count
            Case 0 : StatusText.Text = "Birlikte hareket edecek pencereleri seçin."
            Case 1 : StatusText.Text = "En az bir pencere daha seçin."
            Case Else : StatusText.Text = $"{WindowList.SelectedItems.Count} pencere seçildi."
        End Select
    End Sub

    Private Sub LinkButton_Click(sender As Object, e As RoutedEventArgs) Handles LinkButton.Click
        Dim items = WindowList.SelectedItems.Cast(Of WindowItem)().ToList()
        Dim problem = Engine.Link(items, preferences.Layout, preferences.Gap)
        If problem IsNot Nothing Then
            StatusText.Text = problem
            Return
        End If

        RefreshWindows()
        StatusText.Text = $"{items.Count} pencere birleştirildi. Birini taşıyın, diğerleri de gelir."
    End Sub

    ' Son seçilen dizilim sonraki gruplar için de kullanılır; kapanışta kaydedilir.
    Private Sub Engine_LayoutChanged(group As LinkGroup) Handles Engine.LayoutChanged
        preferences.Layout = group.Layout
        preferences.Gap = group.Gap
    End Sub

    Private Sub Unlink_Click(sender As Object, e As RoutedEventArgs)
        Engine.Unlink(CType(CType(sender, Button).DataContext, LinkGroup))
        RefreshWindows()
        StatusText.Text = "Pencereler ayrıldı."
    End Sub

    Private Sub Engine_MemberClosed(title As String, dissolved As Boolean) Handles Engine.MemberClosed
        RefreshWindows()
        StatusText.Text = If(dissolved,
            $"‘{title}’ kapandı, bağlantı çözüldü.",
            $"‘{title}’ kapandı. Kalan pencereler hâlâ birleşik.")
    End Sub

    Private Sub Options_Click(sender As Object, e As RoutedEventArgs) Handles MinimizeBox.Click, RaiseBox.Click
        preferences.MinimizeTogether = MinimizeBox.IsChecked.GetValueOrDefault()
        preferences.RaiseTogether = RaiseBox.IsChecked.GetValueOrDefault()
        preferences.Save()
        Engine.MinimizeTogether = preferences.MinimizeTogether
        Engine.RaiseTogether = preferences.RaiseTogether
    End Sub

End Class
