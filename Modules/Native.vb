Imports System.Runtime.InteropServices
Imports System.Text

''' <summary>Uygulamanın kullandığı tüm Win32 çağrıları.</summary>
Friend Module Native

    <StructLayout(LayoutKind.Sequential)>
    Friend Structure NativeRect
        Public Left As Integer
        Public Top As Integer
        Public Right As Integer
        Public Bottom As Integer

        Public ReadOnly Property Width As Integer
            Get
                Return Right - Left
            End Get
        End Property

        Public ReadOnly Property Height As Integer
            Get
                Return Bottom - Top
            End Get
        End Property
    End Structure

    Friend Delegate Function EnumWindowsProc(hWnd As IntPtr, lParam As IntPtr) As Boolean

    Friend Delegate Sub WinEventProc(hook As IntPtr, eventId As UInteger, hWnd As IntPtr,
                                     idObject As Integer, idChild As Integer,
                                     threadId As UInteger, time As UInteger)

    Friend Delegate Function MonitorEnumProc(monitor As IntPtr, hdc As IntPtr, ByRef bounds As NativeRect, lParam As IntPtr) As Boolean

    Friend Const GWL_EXSTYLE As Integer = -20
    Friend Const WS_EX_TOPMOST As Integer = &H8
    Friend Const WS_EX_TOOLWINDOW As Integer = &H80
    Friend Const GCLP_HICON As Integer = -14
    Friend Const GCLP_HICONSM As Integer = -34

    Friend Const SWP_NOSIZE As UInteger = &H1
    Friend Const SWP_NOMOVE As UInteger = &H2
    Friend Const SWP_NOZORDER As UInteger = &H4
    Friend Const SWP_NOACTIVATE As UInteger = &H10
    Friend Const SWP_ASYNCWINDOWPOS As UInteger = &H4000

    Friend Const SW_SHOWNOACTIVATE As Integer = 4
    Friend Const SW_SHOWMINNOACTIVE As Integer = 7
    Friend Const SW_RESTORE As Integer = 9

    Friend Const EVENT_SYSTEM_FOREGROUND As UInteger = &H3
    Friend Const EVENT_SYSTEM_MOVESIZESTART As UInteger = &HA
    Friend Const EVENT_SYSTEM_MOVESIZEEND As UInteger = &HB
    Friend Const EVENT_SYSTEM_MINIMIZESTART As UInteger = &H16
    Friend Const EVENT_SYSTEM_MINIMIZEEND As UInteger = &H17
    Friend Const EVENT_OBJECT_DESTROY As UInteger = &H8001UI
    Friend Const EVENT_OBJECT_LOCATIONCHANGE As UInteger = &H800BUI

    Friend Const WINEVENT_SKIPOWNPROCESS As UInteger = 2

    Friend Const DWMWA_EXTENDED_FRAME_BOUNDS As Integer = 9
    Friend Const DWMWA_CLOAKED As Integer = 14
    Friend Const DWMWA_USE_IMMERSIVE_DARK_MODE As Integer = 20
    Friend Const DWMWA_CAPTION_COLOR As Integer = 35

    Friend Const WM_GETICON As UInteger = &H7F
    Friend Const SMTO_ABORTIFHUNG As UInteger = 2

    <DllImport("user32.dll")>
    Friend Function EnumWindows(callback As EnumWindowsProc, lParam As IntPtr) As Boolean
    End Function

    <DllImport("user32.dll")>
    Friend Function EnumDisplayMonitors(hdc As IntPtr, clip As IntPtr, callback As MonitorEnumProc, lParam As IntPtr) As Boolean
    End Function

    <DllImport("user32.dll")>
    Friend Function GetForegroundWindow() As IntPtr
    End Function

    <DllImport("user32.dll")>
    Friend Function SetForegroundWindow(hWnd As IntPtr) As Boolean
    End Function

    <DllImport("user32.dll")>
    Friend Function IsWindow(hWnd As IntPtr) As Boolean
    End Function

    <DllImport("user32.dll")>
    Friend Function IsWindowVisible(hWnd As IntPtr) As Boolean
    End Function

    <DllImport("user32.dll")>
    Friend Function IsIconic(hWnd As IntPtr) As Boolean
    End Function

    <DllImport("user32.dll")>
    Friend Function IsZoomed(hWnd As IntPtr) As Boolean
    End Function

    <DllImport("user32.dll")>
    Friend Function IsHungAppWindow(hWnd As IntPtr) As Boolean
    End Function

    <DllImport("user32.dll", CharSet:=CharSet.Unicode)>
    Friend Function GetWindowText(hWnd As IntPtr, text As StringBuilder, maxCount As Integer) As Integer
    End Function

    <DllImport("user32.dll")>
    Friend Function GetWindowRect(hWnd As IntPtr, ByRef bounds As NativeRect) As Boolean
    End Function

    <DllImport("user32.dll", SetLastError:=True)>
    Friend Function SetWindowPos(hWnd As IntPtr, insertAfter As IntPtr, x As Integer, y As Integer,
                                 cx As Integer, cy As Integer, flags As UInteger) As Boolean
    End Function

    <DllImport("user32.dll")>
    Friend Function ShowWindowAsync(hWnd As IntPtr, command As Integer) As Boolean
    End Function

    <DllImport("user32.dll", EntryPoint:="GetWindowLongW")>
    Friend Function GetWindowLong(hWnd As IntPtr, index As Integer) As Integer
    End Function

    <DllImport("user32.dll", EntryPoint:="GetClassLongPtrW")>
    Friend Function GetClassLongPtr(hWnd As IntPtr, index As Integer) As IntPtr
    End Function

    <DllImport("user32.dll")>
    Friend Function GetWindowThreadProcessId(hWnd As IntPtr, ByRef processId As UInteger) As UInteger
    End Function

    <DllImport("user32.dll", EntryPoint:="SendMessageTimeoutW")>
    Friend Function SendMessageTimeout(hWnd As IntPtr, message As UInteger, wParam As IntPtr, lParam As IntPtr,
                                       flags As UInteger, timeout As UInteger, ByRef result As IntPtr) As IntPtr
    End Function

    <DllImport("user32.dll")>
    Friend Function SetWinEventHook(eventMin As UInteger, eventMax As UInteger, hModule As IntPtr,
                                    callback As WinEventProc, processId As UInteger, threadId As UInteger,
                                    flags As UInteger) As IntPtr
    End Function

    <DllImport("user32.dll")>
    Friend Function UnhookWinEvent(hook As IntPtr) As Boolean
    End Function

    <DllImport("dwmapi.dll")>
    Friend Function DwmGetWindowAttribute(hWnd As IntPtr, attribute As Integer, ByRef value As Integer, size As Integer) As Integer
    End Function

    <DllImport("dwmapi.dll", EntryPoint:="DwmGetWindowAttribute")>
    Friend Function DwmGetWindowBounds(hWnd As IntPtr, attribute As Integer, ByRef value As NativeRect, size As Integer) As Integer
    End Function

    <DllImport("dwmapi.dll")>
    Friend Function DwmSetWindowAttribute(hWnd As IntPtr, attribute As Integer, ByRef value As Integer, size As Integer) As Integer
    End Function

End Module
