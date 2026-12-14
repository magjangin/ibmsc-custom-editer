Imports System.Text
Imports iBMSC.Editor

Partial Public Class MainWindow
    Private Sub PopulateWavList(Optional ByVal includeValues As Boolean = True)
        Dim count As Integer = UBound(hWAV)
        Dim items(count - 1) As Object
        If includeValues Then
            For idx As Integer = 1 To count
                items(idx - 1) = C10to36(idx, 3) & ": " & hWAV(idx)
            Next
        Else
            For idx As Integer = 1 To count
                items(idx - 1) = C10to36(idx, 3) & ":"
            Next
        End If

        LWAV.Visible = False
        LWAV.BeginUpdate()
        Try
            LWAV.Items.Clear()
            LWAV.Items.AddRange(items)
            If LWAV.Items.Count > 0 Then LWAV.SelectedIndex = 0
        Finally
            LWAV.EndUpdate()
            LWAV.Visible = True
        End Try
    End Sub

    Private Sub OpenBMS(ByVal xStrAll As String)
        KMouseOver = -1

        'Line feed validation: will remove some empty lines
        xStrAll = Replace(Replace(Replace(xStrAll, vbLf, vbCr), vbCr & vbCr, vbCr), vbCr, vbCrLf)

        Dim xStrLine() As String = Split(xStrAll, vbCrLf, , CompareMethod.Text)
        Dim xI1 As Integer
        Dim sLine As String
        Dim xExpansionBuilder As New StringBuilder()
        ReDim Notes(0)
        ReDim mColumn(999)
        ReDim hWAV(MaxWavIndex)
        ReDim hBPM(1295)    'x10000
        ReDim hSTOP(1295)
        ReDim hSCROLL(1295)
        Me.InitializeNewBMS()
        Me.InitializeOpenBMS()

        With Notes(0)
            .ColumnIndex = niBPM
            .VPosition = -1
            .Value = 1200000
        End With

        Dim xStack As Integer = 0
        Dim xWavKeyLength As Integer = 2

        For Each sLine In xStrLine
            Dim sLineTrim As String = sLine.Trim
            If xStack > 0 Then GoTo Expansion

            If sLineTrim.StartsWith("#") AndAlso Mid(sLineTrim, 5, 3) = "02:" Then
                Dim xIndex As Integer = CInt(Val(Mid(sLineTrim, 2, 3)))
                Dim xRatio As Double = Val(Mid(sLineTrim, 8))
                If xIndex >= 0 AndAlso xIndex <= UBound(MeasureLength) AndAlso xRatio > 0.0R Then
                    Dim xxD As Long = GetDenominator(xRatio)
                    MeasureLength(xIndex) = xRatio * 192.0R
                    LBeat.Items(xIndex) = Add3Zeros(xIndex) & ": " & xRatio & If(xxD > 10000, "", " ( " & CLng(xRatio * xxD) & " / " & xxD & " ) ")
                End If

            ElseIf sLineTrim.StartsWith("#WAV", StringComparison.CurrentCultureIgnoreCase) Then
                Dim xValue As String = Mid(sLineTrim, Len("#WAV") + 1).Trim
                Dim xSeparator As Integer = xValue.IndexOfAny(New Char() {" "c, ControlChars.Tab})
                If xSeparator > 0 Then
                    Dim xIndexText As String = Mid(xValue, 1, xSeparator)
                    Dim xIndex As Integer = C36to10(xIndexText)
                    If xIndexText.Length >= 3 Then xWavKeyLength = 3
                    If xIndex >= 1 AndAlso xIndex <= UBound(hWAV) Then hWAV(xIndex) = Mid(xValue, xSeparator + 2).Trim
                End If

            ElseIf sLineTrim.StartsWith("#BPM", StringComparison.CurrentCultureIgnoreCase) AndAlso Not Mid(sLineTrim, Len("#BPM") + 1, 1).Trim = "" Then  'If BPM##
                Dim bpmIdx As Integer = C36to10(Mid(sLineTrim, Len("#BPM") + 1, 2))
                If bpmIdx >= 1 AndAlso bpmIdx <= UBound(hBPM) Then
                    hBPM(bpmIdx) = CLng(Val(Mid(sLineTrim, Len("#BPM") + 4)) * 10000)
                End If

            ElseIf sLineTrim.StartsWith("#STOP", StringComparison.CurrentCultureIgnoreCase) Then
                Dim stopIdx As Integer = C36to10(Mid(sLineTrim, Len("#STOP") + 1, 2))
                If stopIdx >= 1 AndAlso stopIdx <= UBound(hSTOP) Then
                    hSTOP(stopIdx) = CLng(Val(Mid(sLineTrim, Len("#STOP") + 4)) * 10000)
                End If

            ElseIf sLineTrim.StartsWith("#SCROLL", StringComparison.CurrentCultureIgnoreCase) Then
                Dim scIdx As Integer = C36to10(Mid(sLineTrim, Len("#SCROLL") + 1, 2))
                If scIdx >= 1 AndAlso scIdx <= UBound(hSCROLL) Then
                    hSCROLL(scIdx) = CLng(Val(Mid(sLineTrim, Len("#SCROLL") + 4)) * 10000)
                End If

            ElseIf sLineTrim.StartsWith("#TITLE", StringComparison.CurrentCultureIgnoreCase) Then
                THTitle.Text = Mid(sLineTrim, Len("#TITLE") + 1).Trim

            ElseIf sLineTrim.StartsWith("#ARTIST", StringComparison.CurrentCultureIgnoreCase) Then
                THArtist.Text = Mid(sLineTrim, Len("#ARTIST") + 1).Trim

            ElseIf sLineTrim.StartsWith("#GENRE", StringComparison.CurrentCultureIgnoreCase) Then
                THGenre.Text = Mid(sLineTrim, Len("#GENRE") + 1).Trim

            ElseIf sLineTrim.StartsWith("#BPM", StringComparison.CurrentCultureIgnoreCase) Then  'If BPM ####
                Dim baseBpmScaled As Long = CLng(Val(Mid(sLineTrim, Len("#BPM") + 1).Trim) * 10000)
                If baseBpmScaled <= 0 Then baseBpmScaled = 1200000
                Notes(0).Value = baseBpmScaled
                THBPM.SetValClamped(CDec(Notes(0).Value / 10000.0R))

            ElseIf sLineTrim.StartsWith("#PLAYER", StringComparison.CurrentCultureIgnoreCase) Then
                Dim xInt As Integer = CInt(Val(Mid(sLineTrim, Len("#PLAYER") + 1).Trim))
                If xInt >= 1 AndAlso xInt <= CHPlayer.Items.Count Then _
                    CHPlayer.SelectedIndex = xInt - 1

            ElseIf sLineTrim.StartsWith("#RANK", StringComparison.CurrentCultureIgnoreCase) Then
                Dim xInt As Integer = CInt(Val(Mid(sLineTrim, Len("#RANK") + 1).Trim))
                If xInt >= 0 AndAlso xInt < CHRank.Items.Count Then _
                    CHRank.SelectedIndex = xInt

            ElseIf sLineTrim.StartsWith("#PLAYLEVEL", StringComparison.CurrentCultureIgnoreCase) Then
                THPlayLevel.Text = Mid(sLineTrim, Len("#PLAYLEVEL") + 1).Trim

            ElseIf sLineTrim.StartsWith("#SUBTITLE", StringComparison.CurrentCultureIgnoreCase) Then
                THSubTitle.Text = Mid(sLineTrim, Len("#SUBTITLE") + 1).Trim

            ElseIf sLineTrim.StartsWith("#SUBARTIST", StringComparison.CurrentCultureIgnoreCase) Then
                THSubArtist.Text = Mid(sLineTrim, Len("#SUBARTIST") + 1).Trim

            ElseIf sLineTrim.StartsWith("#STAGEFILE", StringComparison.CurrentCultureIgnoreCase) Then
                THStageFile.Text = Mid(sLineTrim, Len("#STAGEFILE") + 1).Trim

            ElseIf sLineTrim.StartsWith("#BANNER", StringComparison.CurrentCultureIgnoreCase) Then
                THBanner.Text = Mid(sLineTrim, Len("#BANNER") + 1).Trim

            ElseIf sLineTrim.StartsWith("#BACKBMP", StringComparison.CurrentCultureIgnoreCase) Then
                THBackBMP.Text = Mid(sLineTrim, Len("#BACKBMP") + 1).Trim

            ElseIf sLineTrim.StartsWith("#DIFFICULTY", StringComparison.CurrentCultureIgnoreCase) Then
                Dim diffVal As Integer
                If Integer.TryParse(Mid(sLineTrim, Len("#DIFFICULTY") + 1).Trim, diffVal) AndAlso diffVal >= 0 AndAlso diffVal < CHDifficulty.Items.Count Then
                    CHDifficulty.SelectedIndex = diffVal
                End If

            ElseIf sLineTrim.StartsWith("#DEFEXRANK", StringComparison.CurrentCultureIgnoreCase) Then
                THExRank.Text = Mid(sLineTrim, Len("#DEFEXRANK") + 1).Trim

            ElseIf sLineTrim.StartsWith("#TOTAL", StringComparison.CurrentCultureIgnoreCase) Then
                Dim xStr As String = Mid(sLineTrim, Len("#TOTAL") + 1).Trim
                THTotal.Text = xStr

            ElseIf sLineTrim.StartsWith("#COMMENT", StringComparison.CurrentCultureIgnoreCase) Then
                Dim xStr As String = Mid(sLineTrim, Len("#COMMENT") + 1).Trim
                If xStr.StartsWith("""") Then xStr = Mid(xStr, 2)
                If xStr.EndsWith("""") Then xStr = Mid(xStr, 1, Len(xStr) - 1)
                THComment.Text = xStr

            ElseIf sLineTrim.StartsWith("#LNTYPE", StringComparison.CurrentCultureIgnoreCase) Then
                If Val(Mid(sLineTrim, Len("#LNTYPE") + 1).Trim) = 1 Then CHLnObj.SelectedIndex = 0

            ElseIf sLineTrim.StartsWith("#LNOBJ", StringComparison.CurrentCultureIgnoreCase) Then
                Dim xValue As Integer = C36to10(Mid(sLineTrim, Len("#LNOBJ") + 1).Trim)
                If xValue >= 0 AndAlso xValue < CHLnObj.Items.Count Then
                    CHLnObj.SelectedIndex = xValue
                End If

            ElseIf sLineTrim.StartsWith("#") AndAlso Mid(sLineTrim, 7, 1) = ":" Then   'If the line contains Ks
                Dim xIdentifier As String = Mid(sLineTrim, 5, 2)
                If BMSChannelToColumn(xIdentifier) = 0 Then GoTo AddExpansion

            Else
Expansion:      If sLineTrim.StartsWith("#IF", StringComparison.CurrentCultureIgnoreCase) Then
                    xStack += 1 : GoTo AddExpansion
                ElseIf sLineTrim.StartsWith("#ENDIF", StringComparison.CurrentCultureIgnoreCase) Then
                    xStack = Math.Max(0, xStack - 1) : GoTo AddExpansion
                ElseIf sLineTrim.StartsWith("#SWITCH", StringComparison.CurrentCultureIgnoreCase) Then
                    xStack += 1 : GoTo AddExpansion
                ElseIf sLineTrim.StartsWith("#SETSWITCH", StringComparison.CurrentCultureIgnoreCase) Then
                    xStack += 1 : GoTo AddExpansion
                ElseIf sLineTrim.StartsWith("#ENDSW", StringComparison.CurrentCultureIgnoreCase) Then
                    xStack = Math.Max(0, xStack - 1) : GoTo AddExpansion

                ElseIf sLineTrim.StartsWith("#") Then
AddExpansion:       xExpansionBuilder.AppendLine(sLine)
                End If

            End If
        Next

        UpdateMeasureBottom()

        Dim noteBuffer As New List(Of Note)(Math.Max(256, xStrLine.Length * 2))
        noteBuffer.Add(Notes(0))

        xStack = 0
        For Each sLine In xStrLine
            Dim sLineTrim As String = sLine.Trim
            If sLineTrim.StartsWith("#IF", StringComparison.CurrentCultureIgnoreCase) OrElse
               sLineTrim.StartsWith("#SWITCH", StringComparison.CurrentCultureIgnoreCase) OrElse
               sLineTrim.StartsWith("#SETSWITCH", StringComparison.CurrentCultureIgnoreCase) Then
                xStack += 1
                Continue For
            ElseIf sLineTrim.StartsWith("#ENDIF", StringComparison.CurrentCultureIgnoreCase) OrElse
                   sLineTrim.StartsWith("#ENDSW", StringComparison.CurrentCultureIgnoreCase) Then
                xStack = Math.Max(0, xStack - 1)
                Continue For
            End If
            If xStack > 0 Then Continue For

            If Not (sLineTrim.StartsWith("#") AndAlso Mid(sLineTrim, 7, 1) = ":") Then Continue For 'If the line contains Ks

            Dim xMeasure As Integer = CInt(Val(Mid(sLineTrim, 2, 3)))
            If xMeasure < 0 OrElse xMeasure > UBound(MeasureBottom) Then Continue For

            Dim Channel As String = Mid(sLineTrim, 5, 2).ToUpperInvariant()
            Dim baseCol As Integer = BMSChannelToColumn(Channel)
            If baseCol = 0 Then Continue For

            If Channel = "01" Then mColumn(xMeasure) += 1
            Dim xKeyLength As Integer = If(Channel = "03" OrElse Channel = "08" OrElse Channel = "09" OrElse Channel = "SC", 2, xWavKeyLength)
            Dim xKeyZero As String = New String("0"c, xKeyLength)
            Dim payloadLen As Integer = Len(sLineTrim) - 7
            Dim totalSlots As Integer = payloadLen \ xKeyLength
            If totalSlots <= 0 Then Continue For

            Dim colIdx As Integer = baseCol + If(Channel = "01", mColumn(xMeasure) - 1, 0)
            Dim isLN As Boolean = IsChannelLongNote(Channel)
            Dim isHid As Boolean = IsChannelHidden(Channel)
            Dim isMine As Boolean = IsChannelLandmine(Channel)
            Dim mBottom As Double = MeasureBottom(xMeasure)
            Dim mLen As Double = MeasureLength(xMeasure)

            For xI1 = 8 To 8 + (totalSlots - 1) * xKeyLength Step xKeyLength
                Dim xKeyText As String = Mid(sLineTrim, xI1, xKeyLength)
                If xKeyText = xKeyZero Then Continue For

                Dim parsedNote As New Note()
                parsedNote.ColumnIndex = colIdx
                parsedNote.LongNote = isLN
                parsedNote.Hidden = isHid
                parsedNote.Landmine = isMine
                parsedNote.Selected = False
                parsedNote.VPosition = mBottom + mLen * ((xI1 - 8) \ xKeyLength) / CDbl(totalSlots)

                Dim b36Index As Integer = C36to10(xKeyText)
                parsedNote.Value = CLng(b36Index) * 10000L

                If Channel = "03" Then
                    Dim hexBpm As Integer = 0
                    Try
                        hexBpm = Convert.ToInt32(xKeyText, 16)
                    Catch ex As Exception
                        hexBpm = b36Index
                    End Try
                    parsedNote.Value = CLng(hexBpm) * 10000L
                ElseIf Channel = "08" Then
                    parsedNote.Value = If(b36Index >= 1 AndAlso b36Index <= UBound(hBPM), hBPM(b36Index), 0L)
                ElseIf Channel = "09" Then
                    parsedNote.Value = If(b36Index >= 1 AndAlso b36Index <= UBound(hSTOP), hSTOP(b36Index), 0L)
                ElseIf Channel = "SC" Then
                    parsedNote.Value = If(b36Index >= 1 AndAlso b36Index <= UBound(hSCROLL), hSCROLL(b36Index), 0L)
                End If

                noteBuffer.Add(parsedNote)
            Next
        Next

        Notes = noteBuffer.ToArray()

        If NTInput Then ConvertBMSE2NT()

        PopulateWavList(True)

        TExpansion.Text = xExpansionBuilder.ToString()

        SortByVPositionQuick(0, UBound(Notes))
        UpdatePairing()
        CalculateTotalPlayableNotes()
        CalculateGreatestVPosition()
        RefreshPanelAll()
        POStatusRefresh()
    End Sub

    ReadOnly BMSChannelList() As String = {"01", "03", "04", "06", "07", "08", "09",
                                       "11", "12", "13", "14", "15", "16", "18", "19",
                                       "21", "22", "23", "24", "25", "26", "28", "29",
                                       "31", "32", "33", "34", "35", "36", "38", "39",
                                       "41", "42", "43", "44", "45", "46", "48", "49",
                                       "51", "52", "53", "54", "55", "56", "58", "59",
                                       "61", "62", "63", "64", "65", "66", "68", "69",
                                       "D1", "D2", "D3", "D4", "D5", "D6", "D8", "D9",
                                       "E1", "E2", "E3", "E4", "E5", "E6", "E8", "E9",
                                       "SC"}
    ' 71 through 89 are reserved
    '"71", "72", "73", "74", "75", "76", "78", "79",
    '"81", "82", "83", "84", "85", "86", "88", "89",


    Private Function SaveBMS(Optional ByVal wavKeyLength As Integer = 3) As String
        CalculateGreatestVPosition()
        SortByVPositionInsertion()
        UpdatePairing()
        Dim MeasureIndex As Integer
        Dim hasOverlapping As Boolean = False
        'Dim xStrAll As String = ""   'for all 
        Dim xStrMeasure(MeasureAtDisplacement(GreatestVPosition) + 1) As String

        ' We regenerate these when traversing the bms event list.
        ReDim hBPM(0)
        ReDim hSTOP(0)
        ReDim hSCROLL(0)

        Dim xNTInput As Boolean = NTInput
        Dim xKBackUp() As Note = Notes
        If xNTInput Then
            NTInput = False
            ConvertNT2BMSE()
        End If

        Dim tempNote As Note     'Temp K

        Dim xprevNotes(-1) As Note  'Notes too close to the next measure

        For MeasureIndex = 0 To MeasureAtDisplacement(GreatestVPosition) + 1  'For xI1 in each measure
            xStrMeasure(MeasureIndex) = vbCrLf

            Dim consistentDecimalStr = WriteDecimalWithDot(MeasureLength(MeasureIndex) / 192.0R)

            ' Handle fractional measure
            If MeasureLength(MeasureIndex) <> 192.0R Then xStrMeasure(MeasureIndex) &= "#" & Add3Zeros(MeasureIndex) & "02:" & consistentDecimalStr & vbCrLf

            ' Get note count in current measure
            Dim LowerLimit As Integer = Nothing
            Dim UpperLimit As Integer = Nothing
            GetMeasureLimits(MeasureIndex, LowerLimit, UpperLimit)

            If UpperLimit - LowerLimit = 0 Then Continue For 'If there is no K in the current measure then end this loop

            ' Get notes from this measure
            Dim xUPrevText As Integer = UBound(xprevNotes)
            Dim NotesInMeasure(UpperLimit - LowerLimit + xUPrevText) As Note

            ' Copy notes from previous array
            For i = 0 To xUPrevText
                NotesInMeasure(i) = xprevNotes(i)
            Next

            ' Copy notes in current measure
            For i = LowerLimit To UpperLimit - 1
                NotesInMeasure(i - LowerLimit + xprevNotes.Length) = Notes(i)
            Next

            ' Find greatest column.
            ' Since background tracks have the highest column values
            ' this - niB will yield the number of B columns.
            Dim GreatestColumn = 0
            For Each tempNote In NotesInMeasure
                GreatestColumn = Math.Max(tempNote.ColumnIndex, GreatestColumn)
            Next

            ReDim xprevNotes(-1)
            xStrMeasure(MeasureIndex) &= GenerateBackgroundTracks(MeasureIndex, hasOverlapping, NotesInMeasure, GreatestColumn, xprevNotes, wavKeyLength)
            xStrMeasure(MeasureIndex) &= GenerateKeyTracks(MeasureIndex, hasOverlapping, NotesInMeasure, xprevNotes, wavKeyLength)
        Next

        ' Warn about 255 limit if neccesary.
        If hasOverlapping Then MsgBox(Strings.Messages.SaveWarning & vbCrLf &
                                                          Strings.Messages.NoteOverlapError & vbCrLf &
                                                Strings.Messages.SavedFileWillContainErrors, MsgBoxStyle.Exclamation)
        If UBound(hBPM) > IIf(BPMx1296, 1295, 255) Then MsgBox(Strings.Messages.SaveWarning & vbCrLf &
                                                          Strings.Messages.BPMOverflowError & UBound(hBPM) & " > " & IIf(BPMx1296, 1295, 255) & vbCrLf &
                                                Strings.Messages.SavedFileWillContainErrors, MsgBoxStyle.Exclamation)
        If UBound(hSTOP) > IIf(STOPx1296, 1295, 255) Then MsgBox(Strings.Messages.SaveWarning & vbCrLf &
                                                           Strings.Messages.STOPOverflowError & UBound(hSTOP) & " > " & IIf(STOPx1296, 1295, 255) & vbCrLf &
                                                  Strings.Messages.SavedFileWillContainErrors, MsgBoxStyle.Exclamation)
        If UBound(hSCROLL) > 1295 Then MsgBox(Strings.Messages.SaveWarning & vbCrLf &
                                           Strings.Messages.SCROLLOverflowError & UBound(hSCROLL) & " > " & 1295 & vbCrLf &
                                         Strings.Messages.SavedFileWillContainErrors, MsgBoxStyle.Exclamation)

        ' Add expansion text
        Dim xStrExp As String = vbCrLf & "*---------------------- EXPANSION FIELD" & vbCrLf & TExpansion.Text & vbCrLf & vbCrLf
        If TExpansion.Text = "" Then xStrExp = ""

        ' Output main data field.
        Dim xStrMain As String = "*---------------------- MAIN DATA FIELD" & vbCrLf & vbCrLf & Join(xStrMeasure, "") & vbCrLf

        If xNTInput Then
            Notes = xKBackUp
            NTInput = True
        End If

        ' Generate headers now, since we have the unique BPM/STOP/etc declarations.
        Dim xStrHeader As String = GenerateHeaderMeta()
        xStrHeader &= GenerateHeaderIndexedData(wavKeyLength)

        Dim xStrAll As String = xStrHeader & vbCrLf & xStrExp & vbCrLf & xStrMain
        Return xStrAll
    End Function

    Private Function GenerateHeaderMeta() As String
        Dim sb As New StringBuilder(512)
        sb.Append(vbCrLf).Append("*---------------------- HEADER FIELD").Append(vbCrLf).Append(vbCrLf)
        sb.Append("#PLAYER ").Append(CHPlayer.SelectedIndex + 1).Append(vbCrLf)
        sb.Append("#GENRE ").Append(THGenre.Text).Append(vbCrLf)
        sb.Append("#TITLE ").Append(THTitle.Text).Append(vbCrLf)
        sb.Append("#ARTIST ").Append(THArtist.Text).Append(vbCrLf)
        sb.Append("#BPM ").Append(WriteDecimalWithDot(Notes(0).Value / 10000)).Append(vbCrLf)
        sb.Append("#PLAYLEVEL ").Append(THPlayLevel.Text).Append(vbCrLf)
        sb.Append("#RANK ").Append(CHRank.SelectedIndex).Append(vbCrLf)
        sb.Append(vbCrLf)
        If THSubTitle.Text <> "" Then sb.Append("#SUBTITLE ").Append(THSubTitle.Text).Append(vbCrLf)
        If THSubArtist.Text <> "" Then sb.Append("#SUBARTIST ").Append(THSubArtist.Text).Append(vbCrLf)
        If THStageFile.Text <> "" Then sb.Append("#STAGEFILE ").Append(THStageFile.Text).Append(vbCrLf)
        If THBanner.Text <> "" Then sb.Append("#BANNER ").Append(THBanner.Text).Append(vbCrLf)
        If THBackBMP.Text <> "" Then sb.Append("#BACKBMP ").Append(THBackBMP.Text).Append(vbCrLf)
        sb.Append(vbCrLf)
        If CHDifficulty.SelectedIndex > 0 Then sb.Append("#DIFFICULTY ").Append(CHDifficulty.SelectedIndex).Append(vbCrLf)
        If THExRank.Text <> "" Then sb.Append("#DEFEXRANK ").Append(THExRank.Text).Append(vbCrLf)
        If THTotal.Text <> "" Then sb.Append("#TOTAL ").Append(THTotal.Text).Append(vbCrLf)
        If THComment.Text <> "" Then sb.Append("#COMMENT """).Append(THComment.Text).Append("""").Append(vbCrLf)
        If CHLnObj.SelectedIndex > 0 Then
            sb.Append("#LNOBJ ").Append(C10to36(CHLnObj.SelectedIndex)).Append(vbCrLf)
        Else
            sb.Append("#LNTYPE 1").Append(vbCrLf)
        End If
        sb.Append(vbCrLf)
        Return sb.ToString()
    End Function

    Private Function GenerateHeaderIndexedData(Optional ByVal wavKeyLength As Integer = 3) As String
        Dim sb As New StringBuilder(4096)

        For i = 1 To UBound(hWAV)
            If Not String.IsNullOrEmpty(hWAV(i)) Then
                sb.Append("#WAV").Append(C10to36(i, wavKeyLength)).Append(" ").Append(hWAV(i)).Append(vbCrLf)
            End If
        Next
        For i = 1 To UBound(hBPM)
            Dim hexId As String = Hex(i)
            sb.Append("#BPM").Append(If(BPMx1296, C10to36(i), Mid("0" & hexId, Len(hexId)))).Append(" ").Append(WriteDecimalWithDot(hBPM(i) / 10000)).Append(vbCrLf)
        Next
        For i = 1 To UBound(hSTOP)
            Dim hexId As String = Hex(i)
            sb.Append("#STOP").Append(If(STOPx1296, C10to36(i), Mid("0" & hexId, Len(hexId)))).Append(" ").Append(WriteDecimalWithDot(hSTOP(i) / 10000)).Append(vbCrLf)
        Next
        For i = 1 To UBound(hSCROLL)
            sb.Append("#SCROLL").Append(C10to36(i)).Append(" ").Append(WriteDecimalWithDot(hSCROLL(i) / 10000)).Append(vbCrLf)
        Next

        Return sb.ToString()
    End Function

    Private Sub GetMeasureLimits(MeasureIndex As Integer, ByRef LowerLimit As Integer, ByRef UpperLimit As Integer)
        Dim NoteCount As Integer = UBound(Notes)
        If NoteCount < 1 Then
            LowerLimit = 0
            UpperLimit = 0
            Exit Sub
        End If

        ' Binary search first note with MeasureAtDisplacement(VPosition) >= MeasureIndex
        Dim lo As Integer = 1
        Dim hi As Integer = NoteCount
        Dim foundLower As Integer = 0
        Do While lo <= hi
            Dim mid As Integer = (lo + hi) >> 1
            If MeasureAtDisplacement(Notes(mid).VPosition) >= MeasureIndex Then
                foundLower = mid
                hi = mid - 1
            Else
                lo = mid + 1
            End If
        Loop
        LowerLimit = foundLower

        If LowerLimit = 0 Then
            UpperLimit = NoteCount + 1
            LowerLimit = NoteCount + 1
            Exit Sub
        End If

        ' Binary search first note with MeasureAtDisplacement(VPosition) > MeasureIndex
        lo = LowerLimit
        hi = NoteCount
        Dim foundUpper As Integer = NoteCount + 1
        Do While lo <= hi
            Dim mid As Integer = (lo + hi) >> 1
            If MeasureAtDisplacement(Notes(mid).VPosition) > MeasureIndex Then
                foundUpper = mid
                hi = mid - 1
            Else
                lo = mid + 1
            End If
        Loop
        UpperLimit = foundUpper
    End Sub

    Private Function GenerateKeyTracks(MeasureIndex As Integer, ByRef hasOverlapping As Boolean, NotesInMeasure() As Note, ByRef xprevNotes() As Note, Optional ByVal wavKeyLength As Integer = 3) As String
        Dim sb As New StringBuilder()

        ' Pre-bucket notes in this measure by BMS channel in a single O(K) pass
        Dim notesByChannel As New Dictionary(Of String, List(Of Note))(StringComparer.Ordinal)
        For NoteIndex As Integer = 0 To UBound(NotesInMeasure)
            Dim currentNote As Note = NotesInMeasure(NoteIndex)
            Dim ch As String = GetBMSChannelBy(currentNote)
            If ch = "01" Then Continue For
            Dim bucket As List(Of Note) = Nothing
            If Not notesByChannel.TryGetValue(ch, bucket) Then
                bucket = New List(Of Note)(8)
                notesByChannel.Add(ch, bucket)
            End If
            bucket.Add(currentNote)
        Next

        If notesByChannel.Count = 0 Then Return ""

        For Each CurrentBMSChannel As String In BMSChannelList
            If CurrentBMSChannel = "01" Then Continue For

            Dim channelNotes As List(Of Note) = Nothing
            If Not notesByChannel.TryGetValue(CurrentBMSChannel, channelNotes) OrElse channelNotes.Count = 0 Then
                Continue For
            End If

            Dim count As Integer = channelNotes.Count
            Dim relativeMeasurePos(count - 1) As Double
            Dim NoteStrings(count - 1) As String

            For idx As Integer = 0 To count - 1
                Dim currentNote As Note = channelNotes(idx)
                Dim relPos As Double = currentNote.VPosition - MeasureBottom(MeasureAtDisplacement(currentNote.VPosition))
                If relPos < 0 Then relPos = 0
                relativeMeasurePos(idx) = relPos

                If CurrentBMSChannel = "03" Then
                    Dim hexVal As String = Hex(currentNote.Value \ 10000)
                    NoteStrings(idx) = Mid("0" & hexVal, Len(hexVal))
                ElseIf CurrentBMSChannel = "08" Then
                    Dim BpmIndex As Integer
                    For BpmIndex = 1 To UBound(hBPM)
                        If currentNote.Value = hBPM(BpmIndex) Then Exit For
                    Next
                    If BpmIndex > UBound(hBPM) Then
                        ReDim Preserve hBPM(UBound(hBPM) + 1)
                        hBPM(UBound(hBPM)) = currentNote.Value
                    End If
                    Dim hexIdx As String = Hex(BpmIndex)
                    NoteStrings(idx) = If(BPMx1296, C10to36(BpmIndex), Mid("0" & hexIdx, Len(hexIdx)))
                ElseIf CurrentBMSChannel = "09" Then
                    Dim StopIndex As Integer
                    For StopIndex = 1 To UBound(hSTOP)
                        If currentNote.Value = hSTOP(StopIndex) Then Exit For
                    Next
                    If StopIndex > UBound(hSTOP) Then
                        ReDim Preserve hSTOP(UBound(hSTOP) + 1)
                        hSTOP(UBound(hSTOP)) = currentNote.Value
                    End If
                    Dim hexIdx As String = Hex(StopIndex)
                    NoteStrings(idx) = If(STOPx1296, C10to36(StopIndex), Mid("0" & hexIdx, Len(hexIdx)))
                ElseIf CurrentBMSChannel = "SC" Then
                    Dim ScrollIndex As Integer
                    For ScrollIndex = 1 To UBound(hSCROLL)
                        If currentNote.Value = hSCROLL(ScrollIndex) Then Exit For
                    Next
                    If ScrollIndex > UBound(hSCROLL) Then
                        ReDim Preserve hSCROLL(UBound(hSCROLL) + 1)
                        hSCROLL(UBound(hSCROLL)) = currentNote.Value
                    End If
                    NoteStrings(idx) = C10to36(ScrollIndex)
                Else
                    NoteStrings(idx) = C10to36(currentNote.Value \ 10000, wavKeyLength)
                End If
            Next

            Dim xKeyLength As Integer = If(CurrentBMSChannel = "03" OrElse CurrentBMSChannel = "08" OrElse CurrentBMSChannel = "09" OrElse CurrentBMSChannel = "SC", 2, wavKeyLength)
            Dim xKeyZero As String = New String("0"c, xKeyLength)

            Dim xGCD As Double = MeasureLength(MeasureIndex)
            For i As Integer = 0 To UBound(relativeMeasurePos)
                If relativeMeasurePos(i) > 0 Then xGCD = GCD(xGCD, relativeMeasurePos(i))
            Next

            Dim xStrKey(CInt(MeasureLength(MeasureIndex) / xGCD) - 1) As String
            For i As Integer = 0 To UBound(xStrKey)
                xStrKey(i) = xKeyZero
            Next

            For i As Integer = 0 To UBound(relativeMeasurePos)
                Dim slot As Integer = CInt(relativeMeasurePos(i) / xGCD)
                If slot > UBound(xStrKey) Then
                    ReDim Preserve xprevNotes(UBound(xprevNotes) + 1)
                    With xprevNotes(UBound(xprevNotes))
                        .ColumnIndex = BMSChannelToColumn(CurrentBMSChannel)
                        .LongNote = IsChannelLongNote(CurrentBMSChannel)
                        .Hidden = IsChannelHidden(CurrentBMSChannel)
                        .Landmine = IsChannelLandmine(CurrentBMSChannel)
                        .VPosition = MeasureBottom(Math.Min(MeasureIndex + 1, UBound(MeasureBottom)))
                        .Value = C36to10(NoteStrings(i)) * 10000L
                    End With
                    If CurrentBMSChannel = "03" Then _
                        xprevNotes(UBound(xprevNotes)).Value = CLng(Convert.ToInt32(NoteStrings(i), 16)) * 10000L
                    If CurrentBMSChannel = "08" Then _
                        xprevNotes(UBound(xprevNotes)).Value = If(BPMx1296, hBPM(C36to10(NoteStrings(i))), hBPM(Convert.ToInt32(NoteStrings(i), 16)))
                    If CurrentBMSChannel = "09" Then _
                        xprevNotes(UBound(xprevNotes)).Value = If(STOPx1296, hSTOP(C36to10(NoteStrings(i))), hSTOP(Convert.ToInt32(NoteStrings(i), 16)))
                    If CurrentBMSChannel = "SC" Then _
                        xprevNotes(UBound(xprevNotes)).Value = hSCROLL(C36to10(NoteStrings(i)))
                    Continue For
                End If
                If xStrKey(slot) <> xKeyZero Then
                    hasOverlapping = True
                End If

                xStrKey(slot) = NoteStrings(i)
            Next

            sb.Append("#").Append(Add3Zeros(MeasureIndex)).Append(CurrentBMSChannel).Append(":").Append(String.Join("", xStrKey)).Append(vbCrLf)
        Next

        Return sb.ToString()
    End Function

    Private Function GenerateBackgroundTracks(MeasureIndex As Integer, ByRef hasOverlapping As Boolean, NotesInMeasure() As Note, GreatestColumn As Integer, ByRef xprevNotes() As Note, Optional ByVal wavKeyLength As Integer = 3) As String
        If GreatestColumn < niB Then Return ""

        Dim sb As New StringBuilder()
        Dim xKeyZero As String = New String("0"c, wavKeyLength)

        For ColIndex As Integer = niB To GreatestColumn
            Dim colNotes As New List(Of Note)(8)
            For I As Integer = 0 To UBound(NotesInMeasure)
                If NotesInMeasure(I).ColumnIndex = ColIndex Then
                    colNotes.Add(NotesInMeasure(I))
                End If
            Next

            ' Preserve positional #mmm01: lines up to GreatestColumn even when an intermediate B-lane is empty in this measure
            Dim relativeNotePositions(colNotes.Count - 1) As Double
            Dim noteStrings(colNotes.Count - 1) As String
            For idx As Integer = 0 To colNotes.Count - 1
                Dim relPos As Double = colNotes(idx).VPosition - MeasureBottom(MeasureAtDisplacement(colNotes(idx).VPosition))
                If relPos < 0 Then relPos = 0
                relativeNotePositions(idx) = relPos
                noteStrings(idx) = C10to36(colNotes(idx).Value \ 10000, wavKeyLength)
            Next

            Dim xGCD As Double = MeasureLength(MeasureIndex)
            For i As Integer = 0 To UBound(relativeNotePositions)
                If relativeNotePositions(i) > 0 Then xGCD = GCD(xGCD, relativeNotePositions(i))
            Next

            Dim xStrKey(CInt(MeasureLength(MeasureIndex) / xGCD) - 1) As String
            For i As Integer = 0 To UBound(xStrKey)
                xStrKey(i) = xKeyZero
            Next

            For i As Integer = 0 To UBound(relativeNotePositions)
                Dim slot As Integer = CInt(relativeNotePositions(i) / xGCD)
                If slot > UBound(xStrKey) Then
                    ReDim Preserve xprevNotes(UBound(xprevNotes) + 1)
                    With xprevNotes(UBound(xprevNotes))
                        .ColumnIndex = ColIndex
                        .VPosition = MeasureBottom(Math.Min(MeasureIndex + 1, UBound(MeasureBottom)))
                        .Value = C36to10(noteStrings(i)) * 10000L
                    End With
                    Continue For
                End If
                If xStrKey(slot) <> xKeyZero Then hasOverlapping = True
                xStrKey(slot) = noteStrings(i)
            Next

            sb.Append("#").Append(Add3Zeros(MeasureIndex)).Append("01:").Append(String.Join("", xStrKey)).Append(vbCrLf)
        Next

        Return sb.ToString()
    End Function

    Private Function OpenSM(ByVal xStrAll As String) As Boolean
        KMouseOver = -1

        Dim xStrLine() As String = Split(xStrAll, vbCrLf)
        'Remove comments starting with "//"
        For xI1 As Integer = 0 To UBound(xStrLine)
            If xStrLine(xI1).Contains("//") Then xStrLine(xI1) = Mid(xStrLine(xI1), 1, InStr(xStrLine(xI1), "//") - 1)
        Next

        xStrAll = Join(xStrLine, "")
        xStrLine = Split(xStrAll, ";")

        Dim iDiff As Integer = 0
        Dim iCurrentDiff As Integer = 0
        Dim xTempSplit() As String = Split(xStrAll, "#NOTES:")
        Dim xTempStr() As String = {}
        If xTempSplit.Length > 2 Then
            ReDim Preserve xTempStr(UBound(xTempSplit) - 1)
            For xI1 As Integer = 1 To UBound(xTempSplit)
                xTempSplit(xI1) = Mid(xTempSplit(xI1), InStr(xTempSplit(xI1), ":") + 1)
                xTempSplit(xI1) = Mid(xTempSplit(xI1), InStr(xTempSplit(xI1), ":") + 1).Trim
                xTempStr(xI1 - 1) = Mid(xTempSplit(xI1), 1, InStr(xTempSplit(xI1), ":") - 1)
                xTempSplit(xI1) = Mid(xTempSplit(xI1), InStr(xTempSplit(xI1), ":") + 1).Trim
                xTempStr(xI1 - 1) &= " : " & Mid(xTempSplit(xI1), 1, InStr(xTempSplit(xI1), ":") - 1)
            Next

            Dim xDiag As New dgImportSM(xTempStr)
            If xDiag.ShowDialog() = Windows.Forms.DialogResult.Cancel Then Return True
            iDiff = xDiag.iResult
        End If

        Dim sL As String
        ReDim Notes(0)
        ReDim mColumn(999)
        ReDim hWAV(MaxWavIndex)
        ReDim hBPM(1295)    'x10000
        ReDim hSTOP(1295)
        ReDim hSCROLL(1295)
        Me.InitializeNewBMS()

        With Notes(0)
            .ColumnIndex = niBPM
            .VPosition = -1
            .Value = 1200000
        End With

        Dim smNoteBuffer As New List(Of Note)(512)
        smNoteBuffer.Add(Notes(0))

        For Each sL In xStrLine
            If UCase(sL).StartsWith("#TITLE:") Then
                THTitle.Text = Mid(sL, Len("#TITLE:") + 1)

            ElseIf UCase(sL).StartsWith("#SUBTITLE:") Then
                If Not UCase(sL).EndsWith("#SUBTITLE:") Then THTitle.Text &= " " & Mid(sL, Len("#SUBTITLE:") + 1)

            ElseIf UCase(sL).StartsWith("#ARTIST:") Then
                THArtist.Text = Mid(sL, Len("#ARTIST:") + 1)

            ElseIf UCase(sL).StartsWith("#GENRE:") Then
                THGenre.Text = Mid(sL, Len("#GENRE:") + 1)

            ElseIf UCase(sL).StartsWith("#BPMS:") Then
                Dim xLine As String = Mid(sL, Len("#BPMS:") + 1)
                Dim xItem() As String = Split(xLine, ",")

                Dim xVal1 As Double
                Dim xVal2 As Double

                For xI1 As Integer = 0 To UBound(xItem)
                    Dim eqPos As Integer = InStr(xItem(xI1), "=")
                    If eqPos <= 1 Then Continue For
                    xVal1 = Val(Mid(xItem(xI1), 1, eqPos - 1))
                    xVal2 = Val(Mid(xItem(xI1), eqPos + 1))

                    If xVal1 <> 0 Then
                        Dim bpmNote As New Note()
                        bpmNote.ColumnIndex = niBPM
                        bpmNote.VPosition = xVal1 * 48
                        bpmNote.Value = CLng(xVal2 * 10000)
                        smNoteBuffer.Add(bpmNote)
                    Else
                        Dim baseNote As Note = smNoteBuffer(0)
                        baseNote.Value = CLng(xVal2 * 10000)
                        smNoteBuffer(0) = baseNote
                    End If
                Next

            ElseIf UCase(sL).StartsWith("#NOTES:") Then
                If iCurrentDiff <> iDiff Then iCurrentDiff += 1 : GoTo Jump1

                iCurrentDiff += 1
                Dim xLine As String = Mid(sL, Len("#NOTES:") + 1)
                Dim xItem() As String = Split(xLine, ":")
                For xI1 As Integer = 0 To UBound(xItem)
                    xItem(xI1) = xItem(xI1).Trim
                Next

                If xItem.Length <> 6 Then GoTo Jump1

                THPlayLevel.Text = xItem(3)

                Dim xM() As String = Split(xItem(5), ",")
                For xI1 As Integer = 0 To UBound(xM)
                    xM(xI1) = xM(xI1).Trim
                Next

                Dim smCols() As Integer = {niA1, niA2, niA3, niA4}
                For xI1 As Integer = 0 To UBound(xM)
                    Dim measureRows As Integer = Len(xM(xI1)) \ 4
                    If measureRows <= 0 Then Continue For
                    For xI2 As Integer = 0 To (measureRows - 1) * 4 Step 4
                        Dim rowVPos As Double = (192.0R / measureRows) * (xI2 \ 4) + xI1 * 192.0R
                        For lane As Integer = 0 To 3
                            Dim ch As Char = xM(xI1)(xI2 + lane)
                            If ch <> "0"c Then
                                Dim smNote As New Note()
                                smNote.ColumnIndex = smCols(lane)
                                smNote.LongNote = (ch = "2"c OrElse ch = "3"c)
                                smNote.VPosition = rowVPos
                                smNote.Value = 10000
                                smNoteBuffer.Add(smNote)
                            End If
                        Next
                    Next
                Next
Jump1:
            End If
        Next

        Notes = smNoteBuffer.ToArray()

        If NTInput Then ConvertBMSE2NT()

        PopulateWavList(True)

        THBPM.SetValClamped(CDec(Notes(0).Value / 10000.0R))
        SortByVPositionQuick(0, UBound(Notes))
        UpdatePairing()
        CalculateTotalPlayableNotes()
        CalculateGreatestVPosition()
        RefreshPanelAll()
        POStatusRefresh()
        Return False
    End Function

    ''' <summary>Do not clear Undo.</summary>
    Private Sub OpeniBMSC(ByVal Path As String)
        KMouseOver = -1

        Using fs As New FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite),
              br As New BinaryReader(fs, System.Text.Encoding.Unicode)

            If br.ReadInt32 <> &H534D4269 Then GoTo EndOfSub
            If br.ReadByte <> CByte(&H43) Then GoTo EndOfSub
            Dim xMajor As Integer = br.ReadByte
            Dim xMinor As Integer = br.ReadByte
            Dim xBuild As Integer = br.ReadByte

            ClearUndo()
            ReDim Notes(0)
            ReDim mColumn(999)
            ReDim hWAV(MaxWavIndex)
            Me.InitializeNewBMS()
            Me.InitializeOpenBMS()

            With Notes(0)
                .ColumnIndex = niBPM
                .VPosition = -1
                .Value = 1200000
            End With

            Do Until br.BaseStream.Position >= br.BaseStream.Length
                Dim BlockID As Integer = br.ReadInt32()

                Select Case BlockID

                    Case &H66657250     'Preferences
                        Dim xPref As Integer = br.ReadInt32

                        NTInput = CBool(xPref And &H1)
                        TBNTInput.Checked = NTInput
                        mnNTInput.Checked = NTInput
                        POBLong.Enabled = Not NTInput
                        POBLongShort.Enabled = Not NTInput

                        ErrorCheck = CBool(xPref And &H2)
                        TBErrorCheck.Checked = ErrorCheck
                        TBErrorCheck_Click(TBErrorCheck, New System.EventArgs)

                        PreviewOnClick = CBool(xPref And &H4)
                        TBPreviewOnClick.Checked = PreviewOnClick
                        TBPreviewOnClick_Click(TBPreviewOnClick, New System.EventArgs)

                        ShowFileName = CBool(xPref And &H8)
                        TBShowFileName.Checked = ShowFileName
                        TBShowFileName_Click(TBShowFileName, New System.EventArgs)

                        mnSMenu.Checked = CBool(xPref And &H100)
                        mnSTB.Checked = CBool(xPref And &H200)
                        mnSOP.Checked = CBool(xPref And &H400)
                        mnSStatus.Checked = CBool(xPref And &H800)
                        mnSLSplitter.Checked = CBool(xPref And &H1000)
                        mnSRSplitter.Checked = CBool(xPref And &H2000)

                        CGShow.Checked = CBool(xPref And &H4000)
                        CGShowS.Checked = CBool(xPref And &H8000)
                        CGShowBG.Checked = CBool(xPref And &H10000)
                        CGShowM.Checked = CBool(xPref And &H20000)
                        CGShowMB.Checked = CBool(xPref And &H40000)
                        CGShowV.Checked = CBool(xPref And &H80000)
                        CGShowC.Checked = CBool(xPref And &H100000)
                        CGBLP.Checked = CBool(xPref And &H200000)
                        CGSTOP.Checked = CBool(xPref And &H400000)
                        CGSCROLL.Checked = CBool(xPref And &H20000000)
                        CGBPM.Checked = CBool(xPref And &H800000)

                        CGSnap.Checked = CBool(xPref And &H1000000)
                        CGDisableVertical.Checked = CBool(xPref And &H2000000)
                        cVSLockL.Checked = CBool(xPref And &H4000000)
                        cVSLock.Checked = CBool(xPref And &H8000000)
                        cVSLockR.Checked = CBool(xPref And &H10000000)

                        CGDivide.SetValClamped(br.ReadInt32)
                        CGSub.SetValClamped(br.ReadInt32)
                        gSlash = br.ReadInt32
                        CGHeight.SetValClamped(CDec(br.ReadSingle))
                        CGWidth.SetValClamped(CDec(br.ReadSingle))
                        CGB.SetValClamped(br.ReadInt32)

                    Case &H64616548     'Header
                        THTitle.Text = br.ReadString
                        THArtist.Text = br.ReadString
                        THGenre.Text = br.ReadString
                        Notes(0).Value = br.ReadInt64
                        Dim xPlayerRank As Integer = br.ReadByte
                        THPlayLevel.Text = br.ReadString

                        Dim pIdx As Integer = xPlayerRank And &HF
                        Dim rIdx As Integer = xPlayerRank >> 4
                        If pIdx >= 0 AndAlso pIdx < CHPlayer.Items.Count Then CHPlayer.SelectedIndex = pIdx
                        If rIdx >= 0 AndAlso rIdx < CHRank.Items.Count Then CHRank.SelectedIndex = rIdx

                        THSubTitle.Text = br.ReadString
                        THSubArtist.Text = br.ReadString
                        THStageFile.Text = br.ReadString
                        THBanner.Text = br.ReadString
                        THBackBMP.Text = br.ReadString
                        Dim dIdx As Integer = br.ReadByte
                        If dIdx >= 0 AndAlso dIdx < CHDifficulty.Items.Count Then CHDifficulty.SelectedIndex = dIdx
                        THExRank.Text = br.ReadString
                        THTotal.Text = br.ReadString
                        THComment.Text = br.ReadString
                        Dim lnIdx As Integer = br.ReadInt16
                        If lnIdx >= 0 AndAlso lnIdx < CHLnObj.Items.Count Then CHLnObj.SelectedIndex = lnIdx

                    Case &H564157       'WAV List
                        Dim xWAVOptions As Integer = br.ReadByte
                        WAVMultiSelect = CBool(xWAVOptions And &H1)
                        CWAVMultiSelect.Checked = WAVMultiSelect
                        CWAVMultiSelect_CheckedChanged(CWAVMultiSelect, New EventArgs)
                        WAVChangeLabel = CBool(xWAVOptions And &H2)
                        CWAVChangeLabel.Checked = WAVChangeLabel
                        CWAVChangeLabel_CheckedChanged(CWAVChangeLabel, New EventArgs)

                        Dim xWAVCount As Integer = br.ReadInt32
                        For xxi As Integer = 1 To xWAVCount
                            Dim xI As Integer = CInt(br.ReadUInt16())
                            Dim wavStr As String = br.ReadString
                            If xI >= 1 AndAlso xI <= UBound(hWAV) Then hWAV(xI) = wavStr
                        Next

                    Case &H74616542     'Beat
                        nBeatN.SetValClamped(br.ReadInt16)
                        nBeatD.SetValClamped(br.ReadInt16)

                        Dim xBeatChangeMode As Integer = br.ReadByte
                        Dim xBeatChangeList As RadioButton() = {CBeatPreserve, CBeatMeasure, CBeatCut, CBeatScale}
                        If xBeatChangeMode >= 0 AndAlso xBeatChangeMode < xBeatChangeList.Length Then
                            xBeatChangeList(xBeatChangeMode).Checked = True
                            CBeatPreserve_Click(xBeatChangeList(xBeatChangeMode), New System.EventArgs)
                        End If

                        Dim xBeatCount As Integer = br.ReadInt32
                        For xxi As Integer = 1 To xBeatCount
                            Dim xIndex As Integer = br.ReadInt16
                            Dim mLenVal As Double = br.ReadDouble
                            If xIndex >= 0 AndAlso xIndex <= UBound(MeasureLength) Then
                                MeasureLength(xIndex) = mLenVal
                                Dim xRatio As Double = MeasureLength(xIndex) / 192.0R
                                Dim xxD As Long = GetDenominator(xRatio)
                                LBeat.Items(xIndex) = Add3Zeros(xIndex) & ": " & xRatio & If(xxD > 10000, "", " ( " & CLng(xRatio * xxD) & " / " & xxD & " ) ")
                            End If
                        Next

                    Case &H6E707845     'Expansion Code
                        TExpansion.Text = br.ReadString

                    Case &H65746F4E     'Note
                        Dim xNoteUbound As Integer = br.ReadInt32
                        ReDim Preserve Notes(Math.Max(0, xNoteUbound))
                        For i As Integer = 1 To UBound(Notes)
                            Notes(i).FromBinReader(br)
                        Next

                    Case &H6F646E55     'Undo / Redo Commands
                        Dim URCount As Integer = br.ReadInt32   'Should be 100
                        sI = Math.Max(0, Math.Min(99, br.ReadInt32))

                        For xI As Integer = 0 To Math.Min(99, URCount - 1)
                            Dim xUndoCount As Integer = br.ReadInt32
                            Dim xBaseUndo As New UndoRedo.Void
                            Dim xIteratorUndo As UndoRedo.LinkedURCmd = xBaseUndo

                            For xxj As Integer = 1 To xUndoCount
                                Dim xByteLen As Integer = br.ReadInt32
                                Dim xByte() As Byte = br.ReadBytes(xByteLen)
                                Dim cmd = UndoRedo.fromBytes(xByte)
                                If cmd IsNot Nothing Then
                                    xIteratorUndo.Next = cmd
                                    xIteratorUndo = xIteratorUndo.Next
                                End If
                            Next

                            sUndo(xI) = If(xBaseUndo.Next, New UndoRedo.NoOperation)

                            Dim xRedoCount As Integer = br.ReadInt32
                            Dim xBaseRedo As New UndoRedo.Void
                            Dim xIteratorRedo As UndoRedo.LinkedURCmd = xBaseRedo
                            For xxj As Integer = 1 To xRedoCount
                                Dim xByteLen As Integer = br.ReadInt32
                                Dim xByte() As Byte = br.ReadBytes(xByteLen)
                                Dim cmd = UndoRedo.fromBytes(xByte)
                                If cmd IsNot Nothing Then
                                    xIteratorRedo.Next = cmd
                                    xIteratorRedo = xIteratorRedo.Next
                                End If
                            Next
                            sRedo(xI) = If(xBaseRedo.Next, New UndoRedo.NoOperation)
                        Next

                End Select
            Loop

EndOfSub:
        End Using

        TBUndo.Enabled = sUndo(sI) IsNot Nothing AndAlso sUndo(sI).ofType <> UndoRedo.opNoOperation
        TBRedo.Enabled = sRedo(sIA) IsNot Nothing AndAlso sRedo(sIA).ofType <> UndoRedo.opNoOperation
        mnUndo.Enabled = TBUndo.Enabled
        mnRedo.Enabled = TBRedo.Enabled

        PopulateWavList(True)

        THBPM.SetValClamped(CDec(Notes(0).Value / 10000.0R))
        SortByVPositionQuick(0, UBound(Notes))
        UpdatePairing()
        UpdateMeasureBottom()
        CalculateTotalPlayableNotes()
        CalculateGreatestVPosition()
        RefreshPanelAll()
        POStatusRefresh()
    End Sub

    Private Sub SaveiBMSC(ByVal Path As String)
        CalculateGreatestVPosition()
        SortByVPositionInsertion()
        UpdatePairing()

        Try
            Dim dir As String = IO.Path.GetDirectoryName(Path)
            If Not String.IsNullOrEmpty(dir) AndAlso Not IO.Directory.Exists(dir) Then
                IO.Directory.CreateDirectory(dir)
            End If

            Using fs As New IO.FileStream(Path, FileMode.Create, FileAccess.Write, FileShare.Read),
                  bw As New BinaryWriter(fs, System.Text.Encoding.Unicode)

            'bw.Write("iBMSC".ToCharArray)
            bw.Write(&H534D4269)
            bw.Write(CByte(&H43))
            bw.Write(CByte(My.Application.Info.Version.Major))
            bw.Write(CByte(My.Application.Info.Version.Minor))
            bw.Write(CByte(My.Application.Info.Version.Build))

            'Preferences
            'bw.Write("Pref".ToCharArray)
            bw.Write(&H66657250)
            Dim xPref As Integer = 0
            If NTInput Then xPref = xPref Or &H1
            If ErrorCheck Then xPref = xPref Or &H2
            If PreviewOnClick Then xPref = xPref Or &H4
            If ShowFileName Then xPref = xPref Or &H8
            If mnSMenu.Checked Then xPref = xPref Or &H100
            If mnSTB.Checked Then xPref = xPref Or &H200
            If mnSOP.Checked Then xPref = xPref Or &H400
            If mnSStatus.Checked Then xPref = xPref Or &H800
            If mnSLSplitter.Checked Then xPref = xPref Or &H1000
            If mnSRSplitter.Checked Then xPref = xPref Or &H2000
            If gShowGrid Then xPref = xPref Or &H4000
            If gShowSubGrid Then xPref = xPref Or &H8000
            If gShowBG Then xPref = xPref Or &H10000
            If gShowMeasureNumber Then xPref = xPref Or &H20000
            If gShowMeasureBar Then xPref = xPref Or &H40000
            If gShowVerticalLine Then xPref = xPref Or &H80000
            If gShowC Then xPref = xPref Or &H100000
            If gDisplayBGAColumn Then xPref = xPref Or &H200000
            If gSTOP Then xPref = xPref Or &H400000
            If gBPM Then xPref = xPref Or &H800000
            If gSCROLL Then xPref = xPref Or &H20000000
            If gSnap Then xPref = xPref Or &H1000000
            If DisableVerticalMove Then xPref = xPref Or &H2000000
            If spLock(0) Then xPref = xPref Or &H4000000
            If spLock(1) Then xPref = xPref Or &H8000000
            If spLock(2) Then xPref = xPref Or &H10000000
            bw.Write(xPref)
            bw.Write(BitConverter.GetBytes(gDivide))
            bw.Write(BitConverter.GetBytes(gSub))
            bw.Write(BitConverter.GetBytes(gSlash))
            bw.Write(BitConverter.GetBytes(gxHeight))
            bw.Write(BitConverter.GetBytes(gxWidth))
            bw.Write(BitConverter.GetBytes(gColumns))

            'Header
            'bw.Write("Head".ToCharArray)
            bw.Write(&H64616548)
            bw.Write(THTitle.Text)
            bw.Write(THArtist.Text)
            bw.Write(THGenre.Text)
            bw.Write(Notes(0).Value)
            Dim xPlayer As Integer = CHPlayer.SelectedIndex
            Dim xRank As Integer = CHRank.SelectedIndex << 4
            bw.Write(CByte(xPlayer Or xRank))
            bw.Write(THPlayLevel.Text)

            bw.Write(THSubTitle.Text)
            bw.Write(THSubArtist.Text)
            'bw.Write(THMaker.Text)
            bw.Write(THStageFile.Text)
            bw.Write(THBanner.Text)
            bw.Write(THBackBMP.Text)
            'bw.Write(THMidiFile.Text)
            bw.Write(CByte(CHDifficulty.SelectedIndex))
            bw.Write(THExRank.Text)
            bw.Write(THTotal.Text)
            'bw.Write(THVolWAV.Text)
            bw.Write(THComment.Text)
            'bw.Write(THLnType.Text)
            bw.Write(CShort(CHLnObj.SelectedIndex))

            'Wav List
            'bw.Write(("WAV" & vbNullChar).ToCharArray)
            bw.Write(&H564157)

            Dim xWAVOptions As Integer = 0
            If WAVMultiSelect Then xWAVOptions = xWAVOptions Or &H1
            If WAVChangeLabel Then xWAVOptions = xWAVOptions Or &H2
            bw.Write(CByte(xWAVOptions))

            Dim xWAVCount As Integer = 0
            For i As Integer = 1 To UBound(hWAV)
                If i <= Short.MaxValue AndAlso hWAV(i) <> "" Then xWAVCount += 1
            Next
            bw.Write(xWAVCount)

            For i As Integer = 1 To UBound(hWAV)
                If i > Short.MaxValue OrElse hWAV(i) = "" Then Continue For
                bw.Write(CShort(i))
                bw.Write(hWAV(i))
            Next

            'Beat
            'bw.Write("Beat".ToCharArray)
            bw.Write(&H74616542)
            'Dim xNumerator As Short = nBeatN.Value
            'Dim xDenominator As Short = nBeatD.Value
            'Dim xBeatChangeMode As Byte = BeatChangeMode
            bw.Write(CShort(nBeatN.Value))
            bw.Write(CShort(nBeatD.Value))
            bw.Write(CByte(BeatChangeMode))

            Dim xBeatCount As Integer = 0
            For i As Integer = 0 To UBound(MeasureLength)
                If MeasureLength(i) <> 192.0R Then xBeatCount += 1
            Next
            bw.Write(xBeatCount)

            For i As Integer = 0 To UBound(MeasureLength)
                If MeasureLength(i) = 192.0R Then Continue For
                bw.Write(CShort(i))
                bw.Write(MeasureLength(i))
            Next

            'Expansion Code
            'bw.Write("Expn".ToCharArray)
            bw.Write(&H6E707845)
            bw.Write(TExpansion.Text)

            'Note
            'bw.Write("Note".ToCharArray)
            bw.Write(&H65746F4E)
            bw.Write(UBound(Notes))
            For i As Integer = 1 To UBound(Notes)
                Notes(i).WriteBinWriter(bw)
            Next

            'Undo / Redo Commands
            'bw.Write("Undo".ToCharArray)
            bw.Write(&H6F646E55)
            bw.Write(100)
            bw.Write(sI)

            For i As Integer = 0 To 99
                'UndoCommandsCount
                Dim countUndo As Integer = 0
                Dim pUndo As UndoRedo.LinkedURCmd = sUndo(i)
                While pUndo IsNot Nothing
                    countUndo += 1
                    pUndo = pUndo.Next
                End While
                bw.Write(countUndo)

                'UndoCommands
                pUndo = sUndo(i)
                For xxi As Integer = 1 To countUndo
                    Dim bUndo() As Byte = pUndo.toBytes
                    bw.Write(bUndo.Length)  'Length
                    bw.Write(bUndo)         'Command
                    pUndo = pUndo.Next
                Next

                'RedoCommandsCount
                Dim countRedo As Integer = 0
                Dim pRedo As UndoRedo.LinkedURCmd = sRedo(i)
                While pRedo IsNot Nothing
                    countRedo += 1
                    pRedo = pRedo.Next
                End While
                bw.Write(countRedo)

                'RedoCommands
                pRedo = sRedo(i)
                    For xxi As Integer = 1 To countRedo
                        Dim bRedo() As Byte = pRedo.toBytes
                        bw.Write(bRedo.Length)
                        bw.Write(bRedo)
                        pRedo = pRedo.Next
                    Next
                Next

                bw.Flush()
            End Using

        Catch ex As Exception

            MsgBox(ex.Message)

        End Try

    End Sub

End Class
