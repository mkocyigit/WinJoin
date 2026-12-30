Imports System.IO
Imports System.Text.Json

''' <summary>%AppData%\WinJoin\settings.json içinde saklanan tercihler.</summary>
Public Class Settings
    Public Property MinimizeTogether As Boolean = True
    Public Property RaiseTogether As Boolean = True
    Public Property Layout As LinkLayout = LinkLayout.Free
    Public Property Gap As Integer = 8
    Public Property Theme As ThemeChoice = ThemeChoice.System

    Private Shared ReadOnly FilePath As String = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WinJoin", "settings.json")

    Public Shared Function Load() As Settings
        Try
            If File.Exists(FilePath) Then
                Return If(JsonSerializer.Deserialize(Of Settings)(File.ReadAllText(FilePath)), New Settings)
            End If
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is JsonException OrElse TypeOf ex Is UnauthorizedAccessException
            ' Okunamayan ayar dosyası uygulamayı durdurmasın; varsayılanlarla devam edilir.
        End Try
        Return New Settings
    End Function

    Public Sub Save()
        Try
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath))
            File.WriteAllText(FilePath, JsonSerializer.Serialize(Me))
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            ' Kaydedilemezse tercih bu oturum için yine de geçerlidir.
        End Try
    End Sub
End Class
