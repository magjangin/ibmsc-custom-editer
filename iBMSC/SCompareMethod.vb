Public Class FrmCompareMethod

    Dim K() As Long

    Private Sub RenderCurrentArray()
        If K Is Nothing OrElse PMain.DisplayRectangle.Width <= 0 OrElse PMain.DisplayRectangle.Height <= 0 Then Exit Sub
        Using targetGfx = PMain.CreateGraphics()
            Using e1 As BufferedGraphics = BufferedGraphicsManager.Current.Allocate(targetGfx, PMain.DisplayRectangle)
                For xI2 As Integer = 0 To UBound(K)
                    e1.Graphics.DrawLine(Pens.Red, xI2, 0, xI2, CInt(K(xI2) / 20))
                Next
                e1.Render(targetGfx)
            End Using
        End Using
        Application.DoEvents()
    End Sub

    Public Sub SortByVPositionQuick(ByVal xMin As Integer, ByVal xMax As Integer)
        Dim xNote As Long
        Dim iHi As Integer
        Dim iLo As Integer
        Dim xI1 As Integer

        ' If min >= max, the list contains 0 or 1 items so it is sorted.
        If xMin >= xMax Then Exit Sub

        ' Pick the dividing value.
        xI1 = CInt((xMax - xMin) / 2) + xMin
        xNote = K(xI1)

        ' Swap it to the front.
        K(xI1) = K(xMin)

        iLo = xMin
        iHi = xMax
        Do
            ' Look down from hi for a value < med_value.
            Do While K(iHi) >= xNote
                iHi = iHi - 1
                If iHi <= iLo Then Exit Do
            Loop
            If iHi <= iLo Then
                K(iLo) = xNote
                Exit Do
            End If

            ' Swap the lo and hi values.
            K(iLo) = K(iHi)

            ' Look up from lo for a value >= med_value.
            iLo = iLo + 1
            Do While K(iLo) < xNote
                iLo = iLo + 1
                If iLo >= iHi Then Exit Do
            Loop
            If iLo >= iHi Then
                iLo = iHi
                K(iHi) = xNote
                Exit Do
            End If

            ' Swap the lo and hi values.
            K(iHi) = K(iLo)

            RenderCurrentArray()
        Loop

        ' Sort the two sublists.
        SortByVPositionQuick(xMin, iLo - 1)
        SortByVPositionQuick(iLo + 1, xMax)

        RenderCurrentArray()
    End Sub

    Public Sub SortByVPositionBubble() 'One-directional Bubble Sort
        Dim xI1 As Integer = 1
        Dim xNote As Long
        Do While xI1 <= UBound(K)
            If K(xI1 - 1) > K(xI1) Then
                'Swap
                xNote = K(xI1 - 1)
                K(xI1 - 1) = K(xI1)
                K(xI1) = xNote
                'To previous
                If xI1 > 1 Then xI1 -= 2
            End If
            xI1 += 1
            RenderCurrentArray()
        Loop
        RenderCurrentArray()
    End Sub

    Public Sub SortByVPositionInsertion() 'Insertion Sort
        If UBound(K) <= 0 Then Exit Sub
        Dim xNote As Long
        Dim xI1 As Integer
        Dim xI2 As Integer
        For xI1 = 1 To UBound(K)
            xNote = K(xI1)
            For xI2 = xI1 - 1 To 0 Step -1
                If K(xI2) > xNote Then
                    K(xI2 + 1) = K(xI2)
                    If xI2 = 0 Then
                        K(xI2) = xNote
                        Exit For
                    End If
                Else
                    K(xI2 + 1) = xNote
                    Exit For
                End If
                RenderCurrentArray()
            Next
        Next
        RenderCurrentArray()
    End Sub

    Private Sub FrmSetCompareMethod_Load(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles MyBase.Load

    End Sub

    Private Sub FrmSetCompareMethod_Paint(ByVal sender As Object, ByVal e As System.Windows.Forms.PaintEventArgs) Handles Me.Paint
    End Sub

    Private Sub PMain_Paint(ByVal sender As System.Object, ByVal e As System.Windows.Forms.PaintEventArgs) Handles PMain.Paint
        If K Is Nothing Then Exit Sub

    End Sub

    Private Sub bQuickSort_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles bQuickSort.Click
        If K Is Nothing Then Exit Sub
        SortByVPositionQuick(0, UBound(K))
    End Sub

    Private Sub bBubbleSort_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles bBubbleSort.Click
        If K Is Nothing Then Exit Sub
        SortByVPositionBubble()
    End Sub

    Private Sub bInsertionSort_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles bInsertionSort.Click
        If K Is Nothing Then Exit Sub
        SortByVPositionInsertion()
    End Sub

    Private Sub bImport_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles bImport.Click
        Erase K
        K = Form1.ReturnK
        RenderCurrentArray()
    End Sub
End Class