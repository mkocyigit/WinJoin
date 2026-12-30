Imports System.Collections.ObjectModel
Imports System.ComponentModel
Imports System.Runtime.InteropServices
Imports System.Windows.Threading

''' <summary>
''' Pencereleri birbirine bağlar. Sürekli yoklama yapmaz; Windows'un
''' konum, odak, küçültme ve kapanma olaylarını dinler.
''' Olaylar kancayı kuran (arayüz) iş parçacığına geldiği için kilit gerekmez.
''' </summary>
Public Class LinkEngine
    Implements IDisposable

    Private Const SettleMilliseconds As Integer = 250
    Private Const MoveFlags As UInteger = SWP_NOSIZE Or SWP_NOZORDER Or SWP_NOACTIVATE Or SWP_ASYNCWINDOWPOS
    Private Const RaiseFlags As UInteger = SWP_NOSIZE Or SWP_NOMOVE Or SWP_NOACTIVATE Or SWP_ASYNCWINDOWPOS

    Private ReadOnly hooks As New List(Of IntPtr)
    Private ReadOnly hookCallback As WinEventProc = AddressOf OnWinEvent   ' Çöp toplayıcıya karşı alanda tutulur.
    Private WithEvents SettleTimer As New DispatcherTimer With {.Interval = TimeSpan.FromMilliseconds(50)}

    Public ReadOnly Property Groups As New ObservableCollection(Of LinkGroup)
    Public Property MinimizeTogether As Boolean = True
    Public Property RaiseTogether As Boolean = True

    ''' <summary>Birleşik bir pencere kapandı. İkinci değer, grubun tamamen çözülüp çözülmediğidir.</summary>
    Public Event MemberClosed(title As String, dissolved As Boolean)

    ''' <summary>Kullanıcı bir grubun dizilimini veya mesafesini değiştirdi.</summary>
    Public Event LayoutChanged(group As LinkGroup)

    ''' <summary>Pencereleri birleştirir. Başarılıysa Nothing, değilse gösterilecek hata metni döner.</summary>
    Public Function Link(items As IReadOnlyList(Of WindowItem), layout As LinkLayout, gap As Integer) As String
        For Each item In items
            Dim problem = CheckMovable(item)
            If problem IsNot Nothing Then Return problem
        Next

        Dim group As New LinkGroup With {.Layout = layout, .Gap = gap}
        For Each item In items
            Dim member As New LinkMember With {.Item = item}
            GetWindowRect(item.Handle, member.Last)
            group.Members.Add(member)
        Next

        group.OriginX = group.Members(0).Last.Left
        group.OriginY = group.Members(0).Last.Top
        For Each member In group.Members
            Anchor(group, member)
        Next

        Groups.Add(group)
        UpdateHooks()
        AddHandler group.PropertyChanged, AddressOf Group_PropertyChanged
        If group.IsArranged Then Arrange(group, group.Members(0))
        Return Nothing
    End Function

    Public Sub Unlink(group As LinkGroup)
        RemoveHandler group.PropertyChanged, AddressOf Group_PropertyChanged
        Groups.Remove(group)
        UpdateHooks()
    End Sub

    Private Shared Function CheckMovable(item As WindowItem) As String
        If Not IsWindow(item.Handle) Then Return $"‘{item.Title}’ artık açık değil."
        If IsIconic(item.Handle) Then Return $"‘{item.Title}’ simge durumunda. Önce pencereyi açın."
        If IsZoomed(item.Handle) Then Return $"‘{item.Title}’ ekranı kaplıyor. Önce pencereyi küçültün."
        If IsHungAppWindow(item.Handle) Then Return $"‘{item.Title}’ yanıt vermiyor."

        ' Hiçbir şeyi değiştirmeyen bir çağrı: yalnızca taşıma iznimiz var mı diye bakar.
        If Not SetWindowPos(item.Handle, IntPtr.Zero, 0, 0, 0, 0, SWP_NOMOVE Or SWP_NOSIZE Or SWP_NOZORDER Or SWP_NOACTIVATE) Then
            If Marshal.GetLastPInvokeError() = 5 Then
                Return $"‘{item.Title}’ yönetici olarak çalışıyor. Birleştirmek için WinJoin'i de yönetici olarak başlatın."
            End If
            Return $"‘{item.Title}’ taşınmaya izin vermiyor."
        End If
        Return Nothing
    End Function

#Region "Windows olayları"

    Private Sub UpdateHooks()
        If Groups.Count = 0 Then
            SettleTimer.Stop()
            RemoveHooks()
        ElseIf hooks.Count = 0 Then
            AddHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND)
            AddHook(EVENT_SYSTEM_MOVESIZESTART, EVENT_SYSTEM_MOVESIZEEND)
            AddHook(EVENT_SYSTEM_MINIMIZESTART, EVENT_SYSTEM_MINIMIZEEND)
            AddHook(EVENT_OBJECT_DESTROY, EVENT_OBJECT_DESTROY)
            AddHook(EVENT_OBJECT_LOCATIONCHANGE, EVENT_OBJECT_LOCATIONCHANGE)
        End If
    End Sub

    Private Sub AddHook(first As UInteger, last As UInteger)
        hooks.Add(SetWinEventHook(first, last, IntPtr.Zero, hookCallback, 0, 0, WINEVENT_SKIPOWNPROCESS))
    End Sub

    Private Sub RemoveHooks()
        For Each hook In hooks
            UnhookWinEvent(hook)
        Next
        hooks.Clear()
    End Sub

    Private Sub OnWinEvent(hook As IntPtr, eventId As UInteger, hWnd As IntPtr,
                           idObject As Integer, idChild As Integer, threadId As UInteger, time As UInteger)
        ' Yalnızca pencerenin kendisi; imleç, kaydırma çubuğu gibi alt nesneler değil.
        If idObject <> 0 OrElse idChild <> 0 Then Return

        For Each group In Groups
            For Each member In group.Members
                If member.Item.Handle = hWnd Then
                    Handle(eventId, group, member)
                    Return
                End If
            Next
        Next
    End Sub

    Private Sub Handle(eventId As UInteger, group As LinkGroup, member As LinkMember)
        Select Case eventId
            Case EVENT_OBJECT_LOCATIONCHANGE
                OnMoved(group, member)
            Case EVENT_SYSTEM_MOVESIZESTART
                group.Driver = member
                group.IsDragging = True
            Case EVENT_SYSTEM_MOVESIZEEND
                If group.Driver Is member Then
                    OnMoved(group, member)
                    group.IsDragging = False
                    BeginSettle(group)
                End If
            Case EVENT_SYSTEM_FOREGROUND
                If RaiseTogether Then RaiseGroup(group, member)
            Case EVENT_SYSTEM_MINIMIZESTART
                If MinimizeTogether Then ShowOthers(group, member, SW_SHOWMINNOACTIVE, minimized:=False)
            Case EVENT_SYSTEM_MINIMIZEEND
                Place(group, member)   ' Simge durumundayken diğerleri taşınmış olabilir.
                If MinimizeTogether Then ShowOthers(group, member, SW_SHOWNOACTIVATE, minimized:=True)
            Case EVENT_OBJECT_DESTROY
                OnClosed(group, member)
        End Select
    End Sub

#End Region

#Region "Eşitleme"

    Private Sub OnMoved(group As LinkGroup, member As LinkMember)
        ' Simge durumu (-32000) ve tam ekran konumları grubu bozmamalı.
        If IsIconic(member.Item.Handle) OrElse IsZoomed(member.Item.Handle) Then Return
        If group.Driver IsNot Nothing AndAlso group.Driver IsNot member Then Return

        Dim now As NativeRect
        If Not GetWindowRect(member.Item.Handle, now) Then Return

        Dim before = member.Last
        If now.Equals(before) Then Return
        member.Last = now

        If now.Width <> before.Width OrElse now.Height <> before.Height Then
            ' Yeniden boyutlandırma: diğerleri yerinde kalır, bu pencerenin yeri yeniden sabitlenir.
            Anchor(group, member)
            group.WasResized = True
            If Not group.IsDragging Then
                group.Driver = member
                BeginSettle(group)
            End If
            Return
        End If

        ' Gecikmeli gelen kendi taşımamız.
        If now.Left = group.OriginX + member.OffsetX AndAlso now.Top = group.OriginY + member.OffsetY Then Return

        group.Driver = member
        group.OriginX = now.Left - member.OffsetX
        group.OriginY = now.Top - member.OffsetY
        For Each other In group.Members
            If other IsNot member Then Place(group, other)
        Next
        If Not group.IsDragging Then BeginSettle(group)
    End Sub

    Private Shared Sub Anchor(group As LinkGroup, member As LinkMember)
        member.OffsetX = member.Last.Left - group.OriginX
        member.OffsetY = member.Last.Top - group.OriginY
    End Sub

    Private Shared Sub Place(group As LinkGroup, member As LinkMember)
        Dim hWnd = member.Item.Handle
        If IsIconic(hWnd) OrElse IsZoomed(hWnd) Then Return
        SetWindowPos(hWnd, IntPtr.Zero, group.OriginX + member.OffsetX, group.OriginY + member.OffsetY, 0, 0, MoveFlags)
    End Sub

    Private Sub Group_PropertyChanged(sender As Object, e As PropertyChangedEventArgs)
        Dim group = CType(sender, LinkGroup)
        If e.PropertyName = NameOf(LinkGroup.IsArranged) Then Return
        If group.IsArranged Then Arrange(group, group.Members(0))
        RaiseEvent LayoutChanged(group)
    End Sub

    ''' <summary>
    ''' Pencereleri seçilen boşlukla yan yana veya alt alta dizer; sıraları korunur,
    ''' kenarları "fixedMember" ile hizalanır ve o pencere yerinden oynamaz.
    ''' </summary>
    Private Sub Arrange(group As LinkGroup, fixedMember As LinkMember)
        For Each member In group.Members
            MeasureInset(member)
        Next

        Dim isRow = group.Layout = LinkLayout.Row
        Dim ordered = If(isRow,
            group.Members.OrderBy(Function(m) VisibleLeft(m)).ThenBy(Function(m) VisibleTop(m)),
            group.Members.OrderBy(Function(m) VisibleTop(m)).ThenBy(Function(m) VisibleLeft(m))).ToList()

        Dim fixedX = fixedMember.OffsetX
        Dim fixedY = fixedMember.OffsetY
        Dim alignLeft = VisibleLeft(fixedMember)
        Dim alignTop = VisibleTop(fixedMember)
        Dim position = 0
        For Each member In ordered
            member.OffsetX = If(isRow, position, alignLeft) - member.Inset.Left
            member.OffsetY = If(isRow, alignTop, position) - member.Inset.Top
            position += If(isRow, VisibleWidth(member), VisibleHeight(member)) + group.Gap
        Next

        Dim backX = fixedX - fixedMember.OffsetX
        Dim backY = fixedY - fixedMember.OffsetY
        For Each member In group.Members
            member.OffsetX += backX
            member.OffsetY += backY
        Next

        group.Driver = fixedMember
        For Each member In group.Members
            If member IsNot fixedMember Then Place(group, member)
        Next
        BeginSettle(group)
    End Sub

    Private Shared Sub MeasureInset(member As LinkMember)
        Dim hWnd = member.Item.Handle
        If IsIconic(hWnd) OrElse IsZoomed(hWnd) Then Return

        Dim outer, visible As NativeRect
        If Not GetWindowRect(hWnd, outer) Then Return
        If DwmGetWindowBounds(hWnd, DWMWA_EXTENDED_FRAME_BOUNDS, visible, Marshal.SizeOf(Of NativeRect)()) <> 0 Then Return
        member.Inset = New NativeRect With {
            .Left = visible.Left - outer.Left, .Top = visible.Top - outer.Top,
            .Right = outer.Right - visible.Right, .Bottom = outer.Bottom - visible.Bottom}
    End Sub

    Private Shared Function VisibleLeft(m As LinkMember) As Integer
        Return m.OffsetX + m.Inset.Left
    End Function

    Private Shared Function VisibleTop(m As LinkMember) As Integer
        Return m.OffsetY + m.Inset.Top
    End Function

    Private Shared Function VisibleWidth(m As LinkMember) As Integer
        Return m.Last.Width - m.Inset.Left - m.Inset.Right
    End Function

    Private Shared Function VisibleHeight(m As LinkMember) As Integer
        Return m.Last.Height - m.Inset.Top - m.Inset.Bottom
    End Function

    Private Sub BeginSettle(group As LinkGroup)
        group.LastDriveTick = Environment.TickCount64
        SettleTimer.Start()
    End Sub

    ''' <summary>Hareket durulunca gerçek konumları kaydeder ve her pencereyi yeniden sürükleyebilir yapar.</summary>
    Private Sub SettleTimer_Tick(sender As Object, e As EventArgs) Handles SettleTimer.Tick
        Dim waiting = False
        For Each group In Groups
            If group.Driver Is Nothing OrElse group.IsDragging Then Continue For
            If Environment.TickCount64 - group.LastDriveTick < SettleMilliseconds Then
                waiting = True
                Continue For
            End If

            For Each member In group.Members
                Dim hWnd = member.Item.Handle
                If IsIconic(hWnd) OrElse IsZoomed(hWnd) Then Continue For
                Dim before = member.Last
                GetWindowRect(hWnd, member.Last)
                ' Farklı ölçekli monitöre geçen pencere kendi boyutunu değiştirir.
                If member.Last.Width <> before.Width OrElse member.Last.Height <> before.Height Then group.WasResized = True
            Next

            Dim mover = group.Driver
            group.Driver = Nothing
            If group.WasResized AndAlso group.IsArranged Then
                Arrange(group, mover)
                waiting = True
            End If
            group.WasResized = False
        Next
        If Not waiting Then SettleTimer.Stop()
    End Sub

    ''' <summary>
    ''' Odak olayı, Windows pencere sıralamasını bitirmeden gelebilir; o anda yapılan sıralama boşa gider.
    ''' Bu yüzden kısa aralıklarla yinelenir. Sıra zaten doğruysa yinelemenin etkisi yoktur.
    ''' </summary>
    Private Async Sub RaiseGroup(group As LinkGroup, active As LinkMember)
        For Each delay In {20, 80, 200}
            Await Task.Delay(delay)
            If Not Groups.Contains(group) OrElse GetForegroundWindow() <> active.Item.Handle Then Return
            RaiseOthers(group, active)
        Next
    End Sub

    Private Shared Sub RaiseOthers(group As LinkGroup, active As LinkMember)
        Dim activeTopmost = IsTopmost(active)
        Dim previous = active.Item.Handle
        For Each other In group.Members
            If other Is active OrElse IsIconic(other.Item.Handle) Then Continue For
            ' "Her zaman üstte" olan ve olmayan pencereler karıştırılırsa bu özellik diğerine bulaşır.
            If IsTopmost(other) <> activeTopmost Then Continue For
            SetWindowPos(other.Item.Handle, previous, 0, 0, 0, 0, RaiseFlags)
            previous = other.Item.Handle
        Next
    End Sub

    Private Shared Function IsTopmost(member As LinkMember) As Boolean
        Return (GetWindowLong(member.Item.Handle, GWL_EXSTYLE) And WS_EX_TOPMOST) <> 0
    End Function

    Private Shared Sub ShowOthers(group As LinkGroup, source As LinkMember, command As Integer, minimized As Boolean)
        For Each other In group.Members
            If other IsNot source AndAlso IsIconic(other.Item.Handle) = minimized Then
                ShowWindowAsync(other.Item.Handle, command)
            End If
        Next
    End Sub

    Private Sub OnClosed(group As LinkGroup, member As LinkMember)
        group.Members.Remove(member)
        If group.Driver Is member Then
            group.Driver = Nothing
            group.IsDragging = False
        End If

        Dim dissolved = group.Members.Count < 2
        If dissolved Then Unlink(group)
        RaiseEvent MemberClosed(member.Item.Title, dissolved)
    End Sub

#End Region

    Public Sub Dispose() Implements IDisposable.Dispose
        SettleTimer.Stop()
        RemoveHooks()
    End Sub

End Class
