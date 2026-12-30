''' <summary>Bir grubun içindeki tek pencere.</summary>
Public Class LinkMember
    Public Property Item As WindowItem

    ' Grubun ortak başlangıç noktasına göre konum.
    Friend OffsetX As Integer
    Friend OffsetY As Integer

    ' Pencerenin en son bilinen gerçek sınırları.
    Friend Last As NativeRect

    ' Pencere sınırlarının, Windows'un görünmez kenarlıkları yüzünden görünen çerçeveden taşan kısmı.
    Friend Inset As NativeRect
End Class
