''' <summary>Listede gösterilen, birleştirilebilir bir pencere.</summary>
Public Class WindowItem
    Public Property Handle As IntPtr
    Public Property Title As String
    Public Property AppName As String
    Public Property Icon As ImageSource

    ' Ekran okuyucular liste öğesinin adını buradan alır.
    Public Overrides Function ToString() As String
        Return Title
    End Function
End Class
