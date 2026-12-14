Imports System.Windows.Forms

Public Class ColorPicker
    Public OrigColor As Color = Color.Black
    Public NewColor As Color = Color.Black
    Dim DrawingIndex As Integer = 1
    Dim PassiveValueChange As Boolean = False

    Dim mMain As Point = New Point(0, 255)
    Dim mAlpha As Integer = 255
    Dim m1 As Integer = 255

    Public Sub SetOrigColor(ByVal xColor As Color)
        OrigColor = xColor
        SetNewColor(xColor)
    End Sub

    Private Sub OK_Button_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles OK_Button.Click
        Me.DialogResult = System.Windows.Forms.DialogResult.OK
        Me.Close()
    End Sub

    Private Sub Cancel_Button_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Cancel_Button.Click
        Me.DialogResult = System.Windows.Forms.DialogResult.Cancel
        Me.Close()
    End Sub

    Private Sub SetNewColor(ByVal xColor As Color, Optional ByVal xSetText As Boolean = True)
        NewColor = xColor
        RefreshPrev(pPrev.DisplayRectangle)
        If xSetText Then tStr.Text = Mid("0000000" & Hex(xColor.ToArgb), Len(Hex(xColor.ToArgb)))
    End Sub

    Private Sub SetCursor()
        Select Case DrawingIndex
            Case 0
                mMain = New Point(inS.Value / 1000 * 255, (1000 - inL.Value) / 1000 * 255)
                m1 = (360 - inH.Value) * 255 / 360
            Case 1
                mMain = New Point(inH.Value * 255 / 360, (1000 - inL.Value) / 1000 * 255)
                m1 = (1000 - inS.Value) * 255 / 1000
            Case 2
                mMain = New Point(inH.Value * 255 / 360, (1000 - inS.Value) * 255 / 1000)
                m1 = (1000 - inL.Value) * 255 / 1000
            Case 3
                mMain = New Point(inB.Value, 255 - inG.Value)
                m1 = 255 - inR.Value
            Case 4
                mMain = New Point(inB.Value, 255 - inR.Value)
                m1 = 255 - inG.Value
            Case 5
                mMain = New Point(inG.Value, 255 - inR.Value)
                m1 = 255 - inB.Value
        End Select
        mAlpha = inA.Value

    End Sub

    ''' <param name="xH">Hue (0-359)</param>
    ''' <param name="xS">Saturation (0-1000)</param>
    ''' <param name="xL">Lightness (0-1000)</param>
    ''' <param name="xA">Alpha (0-255)</param>
    Private Function HSL2RGB(ByVal xH As Integer, ByVal xS As Integer, ByVal xL As Integer, Optional ByVal xA As Integer = 255) As Color
        If xH > 360 Or xS > 1000 Or xL > 1000 Or xA > 255 Then Return Color.Black

        'Dim xxH As Double = xH
        Dim xxS As Double = xS / 1000
        Dim xxB As Double = (xL - 500) / 500
        Dim xR As Double
        Dim xG As Double
        Dim xB As Double

        If xH < 60 Then
            xB = -1 : xR = 1 : xG = (xH - 30) / 30
        ElseIf xH < 120 Then
            xB = -1 : xG = 1 : xR = (90 - xH) / 30
        ElseIf xH < 180 Then
            xR = -1 : xG = 1 : xB = (xH - 150) / 30
        ElseIf xH < 240 Then
            xR = -1 : xB = 1 : xG = (210 - xH) / 30
        ElseIf xH < 300 Then
            xG = -1 : xB = 1 : xR = (xH - 270) / 30
        Else
            xG = -1 : xR = 1 : xB = (330 - xH) / 30
        End If

        xR = (xR * xxS * (1 - Math.Abs(xxB)) + xxB + 1) * 255 / 2
        xG = (xG * xxS * (1 - Math.Abs(xxB)) + xxB + 1) * 255 / 2
        xB = (xB * xxS * (1 - Math.Abs(xxB)) + xxB + 1) * 255 / 2

        Return Color.FromArgb(xA, xR, xG, xB)
    End Function

    Private Sub PCMain_MouseDown(ByVal sender As Object, ByVal e As System.Windows.Forms.MouseEventArgs) Handles PCMain.MouseDown
        PCMain_MouseMove(sender, e)
    End Sub

    Private Sub PCMain_MouseMove(ByVal sender As Object, ByVal e As System.Windows.Forms.MouseEventArgs) Handles PCMain.MouseMove
        If Not e.Button = Windows.Forms.MouseButtons.Left Then Exit Sub
        mMain = e.Location
        If mMain.X < 0 Then mMain.X = 0
        If mMain.X > 255 Then mMain.X = 255
        If mMain.Y < 0 Then mMain.Y = 0
        If mMain.Y > 255 Then mMain.Y = 255

        Select Case DrawingIndex
            Case 0
                inL.Value = 1000 - mMain.Y / 255 * 1000
                inS.Value = mMain.X / 255 * 1000
            Case 1
                inL.Value = 1000 - mMain.Y / 255 * 1000
                inH.Value = mMain.X / 255 * 360
            Case 2
                inS.Value = 1000 - mMain.Y / 255 * 1000
                inH.Value = mMain.X / 255 * 360
            Case 3
                inG.Value = 255 - mMain.Y
                inB.Value = mMain.X
            Case 4
                inR.Value = 255 - mMain.Y
                inB.Value = mMain.X
            Case 5
                inR.Value = 255 - mMain.Y
                inG.Value = mMain.X
        End Select
    End Sub

    Private Sub PCMain_Paint(ByVal sender As System.Object, ByVal e As System.Windows.Forms.PaintEventArgs) Handles PCMain.Paint
        RefreshMain(e.ClipRectangle)
    End Sub

    Private Sub RefreshMain(ByVal xRegion As Rectangle)
        If xRegion.Width <= 0 OrElse xRegion.Height <= 0 Then Return
        Using targetGfx = PCMain.CreateGraphics()
            Using e1 As BufferedGraphics = BufferedGraphicsManager.Current.Allocate(targetGfx, xRegion)
                Dim xI1 As Integer
                Dim xPrecision As Integer = Math.Max(1, tbPrecision.Value)

                Select Case DrawingIndex
                    Case 0
                        Dim xHue As Integer = inH.Value
                        For xI1 = 0 To 255 Step xPrecision
                            Dim midCol As Color = HSL2RGB(xHue, xI1 / 255 * 1000, 500)
                            Using bTop As New Drawing2D.LinearGradientBrush(New Point(0, 0), New Point(0, 128), Color.White, midCol),
                                  bBot As New Drawing2D.LinearGradientBrush(New Point(0, 128), New Point(0, 256), midCol, Color.Black)
                                e1.Graphics.FillRectangle(bTop, xI1, 0, xPrecision, 128)
                                e1.Graphics.FillRectangle(bBot, xI1, 128, xPrecision, 128)
                            End Using
                        Next
                    Case 1
                        Dim xSaturation As Integer = inS.Value
                        For xI1 = 0 To 255 Step xPrecision
                            Dim midCol As Color = HSL2RGB(xI1 / 255 * 360, xSaturation, 500)
                            Using bTop As New Drawing2D.LinearGradientBrush(New Point(0, 0), New Point(0, 128), Color.White, midCol),
                                  bBot As New Drawing2D.LinearGradientBrush(New Point(0, 128), New Point(0, 256), midCol, Color.Black)
                                e1.Graphics.FillRectangle(bTop, xI1, 0, xPrecision, 128)
                                e1.Graphics.FillRectangle(bBot, xI1, 128, xPrecision, 128)
                            End Using
                        Next
                    Case 2
                        Dim xLightness As Integer = inL.Value
                        For xI1 = 0 To 255 Step xPrecision
                            Using b As New Drawing2D.LinearGradientBrush(New Point(0, 0), New Point(0, 256),
                                                                         HSL2RGB(xI1 / 255 * 360, 1000, xLightness),
                                                                         HSL2RGB(xI1 / 255 * 360, 0, xLightness))
                                e1.Graphics.FillRectangle(b, xI1, 0, xPrecision, 256)
                            End Using
                        Next
                    Case 3
                        Dim xRed As Integer = inR.Value
                        For xI1 = 0 To 255 Step xPrecision
                            Using b As New Drawing2D.LinearGradientBrush(New Point(0, 0), New Point(0, 256),
                                                                         Color.FromArgb(xRed, 255, xI1),
                                                                         Color.FromArgb(xRed, 0, xI1))
                                e1.Graphics.FillRectangle(b, xI1, 0, xPrecision, 256)
                            End Using
                        Next
                    Case 4
                        Dim xGreen As Integer = inG.Value
                        For xI1 = 0 To 255 Step xPrecision
                            Using b As New Drawing2D.LinearGradientBrush(New Point(0, 0), New Point(0, 256),
                                                                         Color.FromArgb(255, xGreen, xI1),
                                                                         Color.FromArgb(0, xGreen, xI1))
                                e1.Graphics.FillRectangle(b, xI1, 0, xPrecision, 256)
                            End Using
                        Next
                    Case 5
                        Dim xBlue As Integer = inB.Value
                        For xI1 = 0 To 255 Step xPrecision
                            Using b As New Drawing2D.LinearGradientBrush(New Point(0, 0), New Point(0, 256),
                                                                         Color.FromArgb(255, xI1, xBlue),
                                                                         Color.FromArgb(0, xI1, xBlue))
                                e1.Graphics.FillRectangle(b, xI1, 0, xPrecision, 256)
                            End Using
                        Next
                End Select

                e1.Graphics.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
                e1.Graphics.DrawEllipse(If(inL.Value > 500, Pens.Black, Pens.White), mMain.X - 4, mMain.Y - 4, 8, 8)

                e1.Render(targetGfx)
            End Using
        End Using
    End Sub

    Private Sub rbH_CheckedChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles rbH.CheckedChanged
        If sender.Checked Then DrawingIndex = 0 : SetCursor() : RefreshMain(PCMain.DisplayRectangle) : Refresh1(PC1.DisplayRectangle) : RefreshA(PCA.DisplayRectangle)
    End Sub

    Private Sub rbS_CheckedChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles rbS.CheckedChanged
        If sender.Checked Then DrawingIndex = 1 : SetCursor() : RefreshMain(PCMain.DisplayRectangle) : Refresh1(PC1.DisplayRectangle) : RefreshA(PCA.DisplayRectangle)
    End Sub

    Private Sub rbL_CheckedChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles rbL.CheckedChanged
        If sender.Checked Then DrawingIndex = 2 : SetCursor() : RefreshMain(PCMain.DisplayRectangle) : Refresh1(PC1.DisplayRectangle) : RefreshA(PCA.DisplayRectangle)
    End Sub

    Private Sub rbR_CheckedChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles rbR.CheckedChanged
        If sender.Checked Then DrawingIndex = 3 : SetCursor() : RefreshMain(PCMain.DisplayRectangle) : Refresh1(PC1.DisplayRectangle) : RefreshA(PCA.DisplayRectangle)
    End Sub

    Private Sub rbG_CheckedChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles rbG.CheckedChanged
        If sender.Checked Then DrawingIndex = 4 : SetCursor() : RefreshMain(PCMain.DisplayRectangle) : Refresh1(PC1.DisplayRectangle) : RefreshA(PCA.DisplayRectangle)
    End Sub

    Private Sub rbB_CheckedChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles rbB.CheckedChanged
        If sender.Checked Then DrawingIndex = 5 : SetCursor() : RefreshMain(PCMain.DisplayRectangle) : Refresh1(PC1.DisplayRectangle) : RefreshA(PCA.DisplayRectangle)
    End Sub

    Private Sub inH_ValueChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles inH.ValueChanged
        If inH.Value = 360 Then inH.Value = 0

        If PassiveValueChange Then Exit Sub
        PassiveValueChange = True
        SetNewColor(HSL2RGB(inH.Value, inS.Value, inL.Value, inA.Value))
        inR.Value = NewColor.R
        inG.Value = NewColor.G
        inB.Value = NewColor.B

        RefreshMain(PCMain.DisplayRectangle)
        Refresh1(PC1.DisplayRectangle)
        RefreshA(PCA.DisplayRectangle)
        PassiveValueChange = False
    End Sub

    Private Sub inS_ValueChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles inS.ValueChanged
        If PassiveValueChange Then Exit Sub
        PassiveValueChange = True
        SetNewColor(HSL2RGB(inH.Value, inS.Value, inL.Value, inA.Value))
        inR.Value = NewColor.R
        inG.Value = NewColor.G
        inB.Value = NewColor.B

        RefreshMain(PCMain.DisplayRectangle)
        Refresh1(PC1.DisplayRectangle)
        RefreshA(PCA.DisplayRectangle)
        PassiveValueChange = False
    End Sub

    Private Sub inL_ValueChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles inL.ValueChanged
        If PassiveValueChange Then Exit Sub
        PassiveValueChange = True
        SetNewColor(HSL2RGB(inH.Value, inS.Value, inL.Value, inA.Value))
        inR.Value = NewColor.R
        inG.Value = NewColor.G
        inB.Value = NewColor.B

        RefreshMain(PCMain.DisplayRectangle)
        Refresh1(PC1.DisplayRectangle)
        RefreshA(PCA.DisplayRectangle)
        PassiveValueChange = False
    End Sub

    Private Sub inR_ValueChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles inR.ValueChanged
        If PassiveValueChange Then Exit Sub
        PassiveValueChange = True
        SetNewColor(Color.FromArgb(inA.Value, inR.Value, inG.Value, inB.Value))
        inH.Value = NewColor.GetHue
        inS.Value = NewColor.GetSaturation * 1000
        inL.Value = NewColor.GetBrightness * 1000

        RefreshMain(PCMain.DisplayRectangle)
        Refresh1(PC1.DisplayRectangle)
        RefreshA(PCA.DisplayRectangle)
        PassiveValueChange = False
    End Sub

    Private Sub inG_ValueChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles inG.ValueChanged
        If PassiveValueChange Then Exit Sub
        PassiveValueChange = True
        SetNewColor(Color.FromArgb(inA.Value, inR.Value, inG.Value, inB.Value))
        inH.Value = NewColor.GetHue
        inS.Value = NewColor.GetSaturation * 1000
        inL.Value = NewColor.GetBrightness * 1000

        RefreshMain(PCMain.DisplayRectangle)
        Refresh1(PC1.DisplayRectangle)
        RefreshA(PCA.DisplayRectangle)
        PassiveValueChange = False
    End Sub

    Private Sub inB_ValueChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles inB.ValueChanged
        If PassiveValueChange Then Exit Sub
        PassiveValueChange = True
        SetNewColor(Color.FromArgb(inA.Value, inR.Value, inG.Value, inB.Value))
        inH.Value = NewColor.GetHue
        inS.Value = NewColor.GetSaturation * 1000
        inL.Value = NewColor.GetBrightness * 1000

        RefreshMain(PCMain.DisplayRectangle)
        Refresh1(PC1.DisplayRectangle)
        RefreshA(PCA.DisplayRectangle)
        PassiveValueChange = False
    End Sub

    Private Sub inA_ValueChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles inA.ValueChanged
        If PassiveValueChange Then Exit Sub
        PassiveValueChange = True
        SetNewColor(Color.FromArgb(inA.Value, inR.Value, inG.Value, inB.Value))

        'RefreshMain(PCMain.DisplayRectangle)
        'Refresh1(PC1.DisplayRectangle)
        RefreshA(PCA.DisplayRectangle)
        PassiveValueChange = False
    End Sub

    Private Sub PC1_MouseDown(ByVal sender As Object, ByVal e As System.Windows.Forms.MouseEventArgs) Handles PC1.MouseDown
        PC1_MouseMove(sender, e)
    End Sub

    Private Sub PC1_MouseMove(ByVal sender As Object, ByVal e As System.Windows.Forms.MouseEventArgs) Handles PC1.MouseMove
        If Not e.Button = Windows.Forms.MouseButtons.Left Then Exit Sub
        m1 = e.Y
        If m1 < 0 Then m1 = 0
        If m1 > 255 Then m1 = 255

        Select Case DrawingIndex
            Case 0
                inH.Value = 360 - m1 / 255 * 360
            Case 1
                inS.Value = 1000 - m1 / 255 * 1000
            Case 2
                inL.Value = 1000 - m1 / 255 * 1000
            Case 3
                inR.Value = 255 - m1
            Case 4
                inG.Value = 255 - m1
            Case 5
                inB.Value = 255 - m1
        End Select
    End Sub

    Private Sub PC1_Paint(ByVal sender As System.Object, ByVal e As System.Windows.Forms.PaintEventArgs) Handles PC1.Paint
        Refresh1(e.ClipRectangle)
    End Sub

    Private Sub Refresh1(ByVal xRegion As Rectangle)
        If xRegion.Width <= 0 OrElse xRegion.Height <= 0 Then Return
        Using targetGfx = PC1.CreateGraphics()
            Using e1 As BufferedGraphics = BufferedGraphicsManager.Current.Allocate(targetGfx, xRegion)
                Dim xI1 As Integer
                Dim xWidth As Integer = PC1.DisplayRectangle.Width
                Dim xPrecision As Integer = Math.Max(1, tbPrecision.Value)

                Select Case DrawingIndex
                    Case 0
                        Dim xxS As Integer = inS.Value
                        Dim xxL As Integer = inL.Value
                        For xI1 = 0 To 255 Step xPrecision
                            Using b As New Drawing.SolidBrush(HSL2RGB((255 - xI1) / 255 * 360, xxS, xxL))
                                e1.Graphics.FillRectangle(b, 0, xI1, xWidth, xPrecision)
                            End Using
                        Next
                    Case 1
                        Dim xxH As Integer = inH.Value
                        Dim xxL As Integer = inL.Value
                        Using b As New Drawing2D.LinearGradientBrush(New Point(0, 0), New Point(0, 256), HSL2RGB(xxH, 1000, xxL), HSL2RGB(xxH, 0, xxL))
                            e1.Graphics.FillRectangle(b, 0, 0, xWidth, 256)
                        End Using
                    Case 2
                        Dim xxH As Integer = inH.Value
                        Dim xxS As Integer = inS.Value
                        Using bTop As New Drawing2D.LinearGradientBrush(New Point(0, 0), New Point(0, 128), HSL2RGB(xxH, xxS, 1000), HSL2RGB(xxH, xxS, 500)),
                              bBot As New Drawing2D.LinearGradientBrush(New Point(0, 128), New Point(0, 256), HSL2RGB(xxH, xxS, 500), HSL2RGB(xxH, xxS, 0))
                            e1.Graphics.FillRectangle(bTop, 0, 0, xWidth, 128)
                            e1.Graphics.FillRectangle(bBot, 0, 128, xWidth, 128)
                        End Using
                    Case 3
                        Dim xxG As Integer = inG.Value
                        Dim xxB As Integer = inB.Value
                        Using b As New Drawing2D.LinearGradientBrush(New Point(0, 0), New Point(0, 256), Color.FromArgb(255, xxG, xxB), Color.FromArgb(0, xxG, xxB))
                            e1.Graphics.FillRectangle(b, 0, 0, xWidth, 256)
                        End Using
                    Case 4
                        Dim xxR As Integer = inR.Value
                        Dim xxB As Integer = inB.Value
                        Using b As New Drawing2D.LinearGradientBrush(New Point(0, 0), New Point(0, 256), Color.FromArgb(xxR, 255, xxB), Color.FromArgb(xxR, 0, xxB))
                            e1.Graphics.FillRectangle(b, 0, 0, xWidth, 256)
                        End Using
                    Case 5
                        Dim xxR As Integer = inR.Value
                        Dim xxG As Integer = inG.Value
                        Using b As New Drawing2D.LinearGradientBrush(New Point(0, 0), New Point(0, 256), Color.FromArgb(xxR, xxG, 255), Color.FromArgb(xxR, xxG, 0))
                            e1.Graphics.FillRectangle(b, 0, 0, xWidth, 256)
                        End Using
                End Select

                Dim xTri1() As Point = {New Point(4, m1), New Point(-1, m1 - 2), New Point(-1, m1 + 2)}
                Dim xTri2() As Point = {New Point(xWidth - 5, m1), New Point(xWidth, m1 - 2), New Point(xWidth, m1 + 2)}

                e1.Graphics.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
                Dim triBrush As Brush = If(inL.Value > 500, Brushes.Black, Brushes.White)
                e1.Graphics.FillPolygon(triBrush, xTri1)
                e1.Graphics.FillPolygon(triBrush, xTri2)

                e1.Render(targetGfx)
            End Using
        End Using
    End Sub

    Private Sub PCA_MouseDown(ByVal sender As Object, ByVal e As System.Windows.Forms.MouseEventArgs) Handles PCA.MouseDown
        PCA_MouseMove(sender, e)
    End Sub

    Private Sub PCA_MouseMove(ByVal sender As Object, ByVal e As System.Windows.Forms.MouseEventArgs) Handles PCA.MouseMove
        If Not e.Button = Windows.Forms.MouseButtons.Left Then Exit Sub
        mAlpha = e.X
        If mAlpha < 0 Then mAlpha = 0
        If mAlpha > 255 Then mAlpha = 255

        inA.Value = mAlpha
    End Sub

    Private Sub PCA_Paint(ByVal sender As System.Object, ByVal e As System.Windows.Forms.PaintEventArgs) Handles PCA.Paint
        RefreshA(e.ClipRectangle)
    End Sub

    Private Sub RefreshA(ByVal xRegion As Rectangle)
        If xRegion.Width <= 0 OrElse xRegion.Height <= 0 Then Return
        Using targetGfx = PCA.CreateGraphics()
            Using e1 As BufferedGraphics = BufferedGraphicsManager.Current.Allocate(targetGfx, xRegion)
                Dim xI1 As Integer
                Dim xHeight As Integer = PCA.DisplayRectangle.Height
                Dim xPrecision As Integer = Math.Max(1, tbPrecision.Value)
                Dim xColor As Color = Color.FromArgb(inR.Value, inG.Value, inB.Value)
                e1.Graphics.DrawImageUnscaledAndClipped(My.Resources.TransparentBG, xRegion)

                For xI1 = 0 To 255 Step xPrecision
                    Using b As New Drawing.SolidBrush(Color.FromArgb(xI1, xColor))
                        e1.Graphics.FillRectangle(b, xI1, 0, xPrecision, xHeight)
                    End Using
                Next

                Dim xTri1() As Point = {New Point(mAlpha, 4), New Point(mAlpha - 2, -1), New Point(mAlpha + 2, -1)}
                Dim xTri2() As Point = {New Point(mAlpha, xHeight - 5), New Point(mAlpha - 2, xHeight), New Point(mAlpha + 2, xHeight)}
                xI1 = inL.Value + (255 - inA.Value) * 1000 / 255

                e1.Graphics.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
                Dim triBrush As Brush = If(xI1 > 500, Brushes.Black, Brushes.White)
                e1.Graphics.FillPolygon(triBrush, xTri1)
                e1.Graphics.FillPolygon(triBrush, xTri2)

                e1.Render(targetGfx)
            End Using
        End Using
    End Sub

    Private Sub tbPrecision_ValueChanged(ByVal sender As Object, ByVal e As System.EventArgs) Handles tbPrecision.ValueChanged
        RefreshMain(PCMain.DisplayRectangle)
        Refresh1(PC1.DisplayRectangle)
        RefreshA(PCA.DisplayRectangle)
    End Sub

    Private Sub pPrev_Paint(ByVal sender As System.Object, ByVal e As System.Windows.Forms.PaintEventArgs) Handles pPrev.Paint
        RefreshPrev(e.ClipRectangle)
    End Sub

    Private Sub RefreshPrev(ByVal xRegion As Rectangle)
        If xRegion.Width <= 0 OrElse xRegion.Height <= 0 Then Return
        Using targetGfx = pPrev.CreateGraphics()
            Using e1 As BufferedGraphics = BufferedGraphicsManager.Current.Allocate(targetGfx, xRegion)
                Dim xFont As Font = pPrev.Font
                e1.Graphics.DrawImageUnscaledAndClipped(My.Resources.TransparentBG, xRegion)

                If xRegion.X < 62 Then
                    Using origBrush As New Drawing.SolidBrush(OrigColor)
                        e1.Graphics.FillRectangle(origBrush, 0, 0, 61, 28)
                    End Using
                    e1.Graphics.DrawLine(SystemPens.WindowFrame, 61, 0, 61, 28)
                    Dim origSize As SizeF = e1.Graphics.MeasureString("Orig", xFont)
                    e1.Graphics.DrawString("Orig", xFont, If(OrigColor.GetBrightness + (255 - OrigColor.A) / 255 > 0.5, Brushes.Black, Brushes.White),
                                           31 - origSize.Width / 2,
                                           14 - origSize.Height / 2)
                End If

                Using newBrush As New Drawing.SolidBrush(NewColor)
                    e1.Graphics.FillRectangle(newBrush, 62, 0, 61, 28)
                End Using
                Dim newSize As SizeF = e1.Graphics.MeasureString("New", xFont)
                e1.Graphics.DrawString("New", xFont, If(NewColor.GetBrightness + (255 - NewColor.A) / 255 > 0.5, Brushes.Black, Brushes.White),
                                       93 - newSize.Width / 2,
                                       14 - newSize.Height / 2)

                e1.Render(targetGfx)
            End Using
        End Using
    End Sub

    Private Sub tStr_GotFocus(ByVal sender As Object, ByVal e As System.EventArgs) Handles tStr.GotFocus
        tStr.SelectAll()
    End Sub

    Private Sub tStr_LostFocus(ByVal sender As Object, ByVal e As System.EventArgs) Handles tStr.LostFocus
        Dim xI1 As Integer

        Try
            xI1 = Convert.ToInt32(tStr.Text, 16)
            SetNewColor(Color.FromArgb(xI1))

            PassiveValueChange = True
            inR.Value = NewColor.R
            inG.Value = NewColor.G
            inB.Value = NewColor.B
            inH.Value = NewColor.GetHue
            inS.Value = NewColor.GetSaturation * 1000
            inL.Value = NewColor.GetBrightness * 1000
            inA.Value = NewColor.A
            SetCursor()

            RefreshMain(PCMain.DisplayRectangle)
            Refresh1(PC1.DisplayRectangle)
            RefreshA(PCA.DisplayRectangle)
            PassiveValueChange = False

        Catch ex As Exception
            MsgBox(ex.Message, MsgBoxStyle.Critical, "Error")
        Finally
            tStr.Text = Mid("0000000" & Hex(NewColor.ToArgb), Len(Hex(NewColor.ToArgb)))
        End Try

    End Sub

    Private Sub tStr_TextChanged(ByVal sender As Object, ByVal e As System.EventArgs) Handles tStr.TextChanged
        If PassiveValueChange Then Exit Sub
        Dim xI1 As Integer

        Try
            xI1 = Convert.ToInt32(tStr.Text, 16)
            SetNewColor(Color.FromArgb(xI1), False)

            PassiveValueChange = True
            inR.Value = NewColor.R
            inG.Value = NewColor.G
            inB.Value = NewColor.B
            inH.Value = NewColor.GetHue
            inS.Value = NewColor.GetSaturation * 1000
            inL.Value = NewColor.GetBrightness * 1000
            inA.Value = NewColor.A
            SetCursor()

            RefreshMain(PCMain.DisplayRectangle)
            Refresh1(PC1.DisplayRectangle)
            RefreshA(PCA.DisplayRectangle)
            PassiveValueChange = False
        Catch ex As Exception
        End Try
    End Sub

    Private Sub ColorPicker_Load(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles MyBase.Load
        Me.Font = MainWindow.Font
    End Sub
End Class
