Imports System.Collections.ObjectModel
Imports System.ComponentModel

''' <summary>Birlikte hareket eden pencereler.</summary>
Public Class LinkGroup
    Implements INotifyPropertyChanged

    Public Const MaxGap As Integer = 200

    Private _layout As LinkLayout
    Private _gap As Integer

    Public Event PropertyChanged As PropertyChangedEventHandler Implements INotifyPropertyChanged.PropertyChanged

    ''' <summary>Serbest yerleşim olduğu gibi korunur; diğerlerinde pencereler Gap kadar boşlukla dizilir.</summary>
    Public Property Layout As LinkLayout
        Get
            Return _layout
        End Get
        Set(value As LinkLayout)
            If _layout = value Then Return
            _layout = value
            RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs(NameOf(Layout)))
            RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs(NameOf(IsArranged)))
        End Set
    End Property

    Public ReadOnly Property IsArranged As Boolean
        Get
            Return _layout <> LinkLayout.Free
        End Get
    End Property

    ''' <summary>Pencerelerin görünen kenarları arasındaki boşluk (piksel).</summary>
    Public Property Gap As Integer
        Get
            Return _gap
        End Get
        Set(value As Integer)
            value = Math.Clamp(value, 0, MaxGap)
            If _gap = value Then Return
            _gap = value
            RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs(NameOf(Gap)))
        End Set
    End Property

    Public ReadOnly Property Members As New ObservableCollection(Of LinkMember)

    Friend OriginX As Integer
    Friend OriginY As Integer

    ' Hareketi o an yöneten pencere. Diğerlerinden gelen konum olayları bizim taşımamızın yankısıdır.
    Friend Driver As LinkMember
    Friend IsDragging As Boolean
    Friend LastDriveTick As Long
    Friend WasResized As Boolean
End Class
