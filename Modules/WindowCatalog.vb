Imports System.Diagnostics
Imports System.Text
Imports System.Windows.Interop
Imports System.Windows.Media.Imaging

''' <summary>Açık pencereleri bulur; başlık, uygulama adı ve simgelerini toplar.</summary>
Friend Module WindowCatalog

    Friend Function GetOpenWindows() As List(Of WindowItem)
        Dim found As New List(Of WindowItem)

        EnumWindows(
            Function(hWnd, lParam)
                Dim item = Describe(hWnd)
                If item IsNot Nothing Then found.Add(item)
                Return True
            End Function, IntPtr.Zero)

        Return found.OrderBy(Function(w) w.AppName, StringComparer.CurrentCultureIgnoreCase).
                     ThenBy(Function(w) w.Title, StringComparer.CurrentCultureIgnoreCase).ToList()
    End Function

    Private Function Describe(hWnd As IntPtr) As WindowItem
        If Not IsWindowVisible(hWnd) Then Return Nothing
        If (GetWindowLong(hWnd, GWL_EXSTYLE) And WS_EX_TOOLWINDOW) <> 0 Then Return Nothing

        ' Askıya alınmış Mağaza uygulamaları ve diğer sanal masaüstleri "görünür" sayılır ama ekranda değildir.
        Dim cloaked = 0
        DwmGetWindowAttribute(hWnd, DWMWA_CLOAKED, cloaked, 4)
        If cloaked <> 0 Then Return Nothing

        Dim text As New StringBuilder(512)
        GetWindowText(hWnd, text, text.Capacity)
        Dim title = text.ToString().Trim()
        If title = "" Then Return Nothing

        Dim processId As UInteger
        GetWindowThreadProcessId(hWnd, processId)
        If processId = CUInt(Environment.ProcessId) Then Return Nothing

        Dim appName = GetProcessName(processId)
        If title = "Program Manager" AndAlso appName = "explorer" Then Return Nothing

        Return New WindowItem With {.Handle = hWnd, .Title = title, .AppName = appName, .Icon = GetIcon(hWnd)}
    End Function

    Private Function GetProcessName(processId As UInteger) As String
        Try
            Using p = Process.GetProcessById(CInt(processId))
                Return p.ProcessName
            End Using
        Catch ex As Exception When TypeOf ex Is ArgumentException OrElse TypeOf ex Is InvalidOperationException
            Return ""   ' Süreç bu arada kapandı.
        End Try
    End Function

    Private Function GetIcon(hWnd As IntPtr) As ImageSource
        Dim icon = IntPtr.Zero
        For Each size In {1, 2, 0}   ' ICON_BIG, ICON_SMALL2, ICON_SMALL
            SendMessageTimeout(hWnd, WM_GETICON, New IntPtr(size), IntPtr.Zero, SMTO_ABORTIFHUNG, 50, icon)
            If icon <> IntPtr.Zero Then Exit For
        Next
        If icon = IntPtr.Zero Then icon = GetClassLongPtr(hWnd, GCLP_HICON)
        If icon = IntPtr.Zero Then icon = GetClassLongPtr(hWnd, GCLP_HICONSM)
        If icon = IntPtr.Zero Then Return Nothing

        Try
            Dim image = Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions())
            image.Freeze()
            Return image
        Catch ex As Exception When TypeOf ex Is Runtime.InteropServices.COMException OrElse TypeOf ex Is ArgumentException
            Return Nothing   ' Simge tanıtıcısı geçersizleşmiş; pencere simgesiz listelenir.
        End Try
    End Function

End Module
