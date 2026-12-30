Imports System.Windows.Threading

''' <summary>
''' Masaüstünün küçük, canlı haritası. Pencereleri gerçek konumlarında çizer;
''' birleşik olanların arasına bağlantı parçasını koyar.
''' </summary>
Public Class LayoutMap
    Inherits FrameworkElement

    Private WithEvents RedrawTimer As New DispatcherTimer With {.Interval = TimeSpan.FromMilliseconds(100)}
    Private scaleFactor As Double
    Private shift As Vector

    Friend Property OpenWindows As IReadOnlyList(Of WindowItem) = Array.Empty(Of WindowItem)()
    Friend Property SelectedWindows As IReadOnlyList(Of WindowItem) = Array.Empty(Of WindowItem)()
    Friend Property Groups As IEnumerable(Of LinkGroup) = Array.Empty(Of LinkGroup)()

    Public Sub New()
        ClipToBounds = True
    End Sub

    ' WinJoin simge durumundayken harita çizilmez.
    Private Sub LayoutMap_IsVisibleChanged(sender As Object, e As DependencyPropertyChangedEventArgs) Handles Me.IsVisibleChanged
        RedrawTimer.IsEnabled = IsVisible
    End Sub

    Private Sub RedrawTimer_Tick(sender As Object, e As EventArgs) Handles RedrawTimer.Tick
        If Window.GetWindow(Me)?.WindowState <> WindowState.Minimized Then InvalidateVisual()
    End Sub

    Protected Overrides Sub OnRender(dc As DrawingContext)
        Dim monitors = GetMonitors()
        If monitors.Count = 0 OrElse ActualWidth < 40 OrElse ActualHeight < 40 Then Return

        Dim desktop = Rect.Empty
        For Each monitor In monitors
            desktop.Union(monitor)
        Next
        scaleFactor = Math.Min(ActualWidth / desktop.Width, ActualHeight / desktop.Height)
        shift = New Vector((ActualWidth - desktop.Width * scaleFactor) / 2 - desktop.X * scaleFactor,
                           (ActualHeight - desktop.Height * scaleFactor) / 2 - desktop.Y * scaleFactor)

        Dim line = Brush("Line")
        Dim accent = Brush("Accent")
        Dim screens As New GeometryGroup With {.FillRule = FillRule.Nonzero}
        For Each monitor In monitors
            Dim area = ToMap(monitor)
            area.Inflate(-1.5, -1.5)
            screens.Children.Add(New RectangleGeometry(area, 5, 5))
        Next
        dc.DrawGeometry(Brush("Surface"), New Pen(line, 1), screens)
        dc.PushClip(screens)

        ' Büyükler altta kalsın ki küçük pencereler görünsün.
        For Each item In OpenWindows.OrderByDescending(Function(w) Area(w))
            If Not SelectedWindows.Contains(item) Then DrawWindow(dc, item, Brush("Hover"), New Pen(line, 1))
        Next
        For Each item In SelectedWindows
            DrawWindow(dc, item, Brush("AccentWash"), New Pen(accent, 1.5) With {.DashStyle = New DashStyle({3, 2}, 0)})
        Next
        For Each group In Groups
            Dim boxes = group.Members.Select(Function(m) DrawWindow(dc, m.Item, Brush("AccentWash"), New Pen(accent, 2))).
                                      Where(Function(r) Not r.IsEmpty).ToList()
            For i = 1 To boxes.Count - 1
                DrawClamp(dc, boxes(i - 1), boxes(i), accent)
            Next
        Next
        dc.Pop()
    End Sub

    Private Function DrawWindow(dc As DrawingContext, item As WindowItem, fill As Brush, outline As Pen) As Rect
        Dim bounds As NativeRect
        If IsIconic(item.Handle) OrElse Not GetWindowRect(item.Handle, bounds) Then Return Rect.Empty

        Dim box = ToMap(New Rect(bounds.Left, bounds.Top, bounds.Width, bounds.Height))
        dc.DrawRoundedRectangle(fill, outline, box, 3, 3)

        If item.Icon IsNot Nothing Then
            Dim size = Math.Min(18, Math.Min(box.Width, box.Height) * 0.6)
            dc.DrawImage(item.Icon, New Rect(box.X + (box.Width - size) / 2, box.Y + (box.Height - size) / 2, size, size))
        End If
        Return box
    End Function

    Private Sub DrawClamp(dc As DrawingContext, a As Rect, b As Rect, fill As Brush)
        ' Birbirine bakan kenarların (veya örtüşen bölgenin) ortası.
        Dim x = (Math.Max(a.Left, b.Left) + Math.Min(a.Right, b.Right)) / 2
        Dim y = (Math.Max(a.Top, b.Top) + Math.Min(a.Bottom, b.Bottom)) / 2
        Dim gapX = Math.Max(a.Left, b.Left) - Math.Min(a.Right, b.Right)
        Dim gapY = Math.Max(a.Top, b.Top) - Math.Min(a.Bottom, b.Bottom)

        dc.PushTransform(New TranslateTransform(x, y))
        If gapY > gapX Then dc.PushTransform(New RotateTransform(90))
        Dim size = Math.Clamp(Math.Min(Math.Min(a.Width, a.Height), Math.Min(b.Width, b.Height)) / 48, 0.4, 1)
        dc.PushTransform(New ScaleTransform(size, size))
        dc.PushTransform(New TranslateTransform(-12, -8))
        dc.DrawGeometry(fill, New Pen(Brush("Surface"), 1.5), CType(FindResource("ClampShape"), Geometry))
        dc.Pop()
        dc.Pop()
        If gapY > gapX Then dc.Pop()
        dc.Pop()
    End Sub

    Private Shared Function Area(item As WindowItem) As Long
        Dim bounds As NativeRect
        GetWindowRect(item.Handle, bounds)
        Return CLng(bounds.Width) * bounds.Height
    End Function

    Private Function ToMap(area As Rect) As Rect
        Return New Rect(area.X * scaleFactor + shift.X, area.Y * scaleFactor + shift.Y,
                        area.Width * scaleFactor, area.Height * scaleFactor)
    End Function

    Private Function Brush(key As String) As Brush
        Return CType(FindResource(key), Brush)
    End Function

    Private Shared Function GetMonitors() As List(Of Rect)
        Dim found As New List(Of Rect)
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero,
            Function(monitor, hdc, ByRef bounds, lParam)
                found.Add(New Rect(bounds.Left, bounds.Top, bounds.Width, bounds.Height))
                Return True
            End Function, IntPtr.Zero)
        Return found
    End Function

End Class
