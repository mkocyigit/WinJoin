Imports System.Diagnostics
Imports System.Threading
Imports Microsoft.Win32

Class Application

    Private instanceMutex As Mutex
    Private isDark As Boolean

    Protected Overrides Sub OnStartup(e As StartupEventArgs)
        MyBase.OnStartup(e)

        ' İki kopya aynı pencereleri farklı yönlere çekebilir.
        ' Uyarı kutusu gösterilmez: kutu açık kaldıkça ikinci süreç de arka planda yaşardı.
        If Not TryBecomeOnlyInstance() Then
            Shutdown()
            Return
        End If

        Dim window As New MainWindow
        MainWindow = window
        window.Show()
    End Sub

    ''' <summary>Başka kopya yoksa True döner; varsa onun penceresini öne getirir.</summary>
    Private Function TryBecomeOnlyInstance() As Boolean
        Try
            instanceMutex = New Mutex(False, "WinJoin.SingleInstance")
            ' Kısa bekleme, tam o sırada kapanmakta olan kopyanın bitmesine izin verir.
            If instanceMutex.WaitOne(500) Then Return True
            If ActivateOtherInstance() Then Return False
            ' Penceresi yoksa diğer kopya hâlâ kapanıyor veya yeni açılıyor demektir.
            Return instanceMutex.WaitOne(2000)
        Catch ex As AbandonedMutexException
            Return True    ' Önceki kopya sahipliği bırakmadan kapanmış; sahiplik bize geçti.
        Catch ex As UnauthorizedAccessException
            ActivateOtherInstance()    ' Diğer kopya yönetici olarak çalışıyor.
            Return False
        End Try
    End Function

    Private Shared Function ActivateOtherInstance() As Boolean
        Using current = Process.GetCurrentProcess()
            For Each other In Process.GetProcessesByName(current.ProcessName)
                Using other
                    If other.Id = current.Id OrElse other.SessionId <> current.SessionId Then Continue For
                    Dim hWnd = other.MainWindowHandle
                    If hWnd = IntPtr.Zero Then Continue For
                    If IsIconic(hWnd) Then ShowWindowAsync(hWnd, SW_RESTORE)
                    SetForegroundWindow(hWnd)
                    Return True
                End Using
            Next
        End Using
        Return False
    End Function

    ''' <summary>Seçilen temayı uygular; sonuç koyuysa True döner.</summary>
    Friend Function ApplyTheme(choice As ThemeChoice) As Boolean
        Dim systemValue = Registry.GetValue("HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1)
        Dim dark = choice = ThemeChoice.Dark OrElse (choice = ThemeChoice.System AndAlso Object.Equals(systemValue, 0))
        If dark <> isDark Then
            isDark = dark
            Resources.MergedDictionaries(0) = New ResourceDictionary With {
                .Source = New Uri($"/Themes/{If(dark, "Dark", "Light")}.xaml", UriKind.Relative)}
        End If
        Return dark
    End Function

End Class
