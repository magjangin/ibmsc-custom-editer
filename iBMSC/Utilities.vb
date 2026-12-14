Imports System.Text.RegularExpressions

Namespace Editor
    Public Module Functions
        Public Const MaxWavIndex As Integer = 46655

        Public Function WriteDecimalWithDot(v As Double) As String
            Static nfi As New System.Globalization.NumberFormatInfo()
            nfi.NumberDecimalSeparator = "."
            Return v.ToString(nfi)
        End Function

        Public Function Add3Zeros(ByVal xNum As Integer) As String
            Dim xStr1 As String = "000" & xNum
            Return Mid(xStr1, Len(xStr1) - 2)
        End Function

        Public Function Add2Zeros(ByVal xNum As Integer) As String
            Dim xStr1 As String = "00" & xNum
            Return Mid(xStr1, Len(xStr1) - 1)
        End Function

        Public Function C10to36S(ByVal xStart As Integer) As Char
            If xStart < 10 Then Return CChar(CStr(xStart)) Else Return Chr(xStart + 55)
        End Function
        Public Function C36to10S(ByVal xChar As Char) As Integer
            Dim xAsc As Integer = Asc(UCase(xChar))
            If xAsc >= 48 And xAsc <= 57 Then
                Return xAsc - 48
            ElseIf xAsc >= 65 And xAsc <= 90 Then
                Return xAsc - 55
            End If
            Return 0
        End Function
        Public Function C10to36(ByVal xStart As Long, Optional ByVal xDigits As Integer = 2) As String
            If xStart < 1 Then xStart = 1
            Dim xValue As Long = xStart
            Dim xRet As String = ""

            Do
                xRet = C10to36S(CInt(xValue Mod 36)) & xRet
                xValue \= 36
            Loop While xValue > 0

            While xRet.Length < xDigits
                xRet = "0" & xRet
            End While

            If xRet.Length > xDigits Then xRet = Mid(xRet, xRet.Length - xDigits + 1)
            Return xRet
        End Function
        Public Function C36to10(ByVal xStart As String) As Integer
            Dim xRet As Integer = 0
            xStart = xStart.Trim

            For xI1 As Integer = 0 To xStart.Length - 1
                xRet = xRet * 36 + C36to10S(xStart.Chars(xI1))
            Next

            Return xRet
        End Function

        Public Function EncodingToString(TextEncoding As System.Text.Encoding) As String
            If TextEncoding Is Nothing Then Return "UTF8"
            If TextEncoding.Equals(System.Text.Encoding.Default) Then Return "System Ansi"
            Select Case TextEncoding.CodePage
                Case 1200 : Return "Little Endian UTF16"
                Case 20127 : Return "ASCII"
                Case 1201 : Return "Big Endian UTF16"
                Case 12000 : Return "Little Endian UTF32"
                Case 65000 : Return "UTF7"
                Case 65001 : Return "UTF8"
                Case 932 : Return "SJIS"
                Case 51949, 949 : Return "EUC-KR"
                Case Else
                    Return "ANSI (" & TextEncoding.EncodingName & ")"
            End Select
        End Function

        ''' <summary>
        ''' Adjust the brightness of a color.
        ''' </summary>
        ''' <param name="cStart">Original Color.</param>
        ''' <param name="iPercent">(-100 to 100) Brightness.</param>
        ''' <param name="iTransparency">(0 - 1) Transparency.</param>
        Public Function AdjustBrightness(ByVal cStart As Color, ByVal iPercent As Single, ByVal iTransparency As Single) As System.Drawing.Color
            If cStart.A = 0 Then
                Return Color.FromArgb(0)
            Else
                Return Color.FromArgb(
                    cStart.A * iTransparency,
                    cStart.R * (100 - Math.Abs(iPercent)) * 0.01 + Math.Abs(CInt(iPercent >= 0) * iPercent) * 2.55,
                    cStart.G * (100 - Math.Abs(iPercent)) * 0.01 + Math.Abs(CInt(iPercent >= 0) * iPercent) * 2.55,
                    cStart.B * (100 - Math.Abs(iPercent)) * 0.01 + Math.Abs(CInt(iPercent >= 0) * iPercent) * 2.55)
            End If
        End Function

        Public Function IdentifiertoLongNote(ByVal I As String) As Boolean
            Dim xI As Integer = CInt(Val(I))
            Return xI >= 50 And xI < 90
        End Function

        Public Function IdentifiertoHidden(ByVal I As String) As Boolean
            Dim xI As Integer = CInt(Val(I))
            Return (xI >= 30 And xI < 50) Or (xI >= 70 And xI < 90)
        End Function

        Public Function ResolveEncoding(ByVal preferredCodePage As Integer, Optional ByVal fallbackCodePage As Integer = 0) As System.Text.Encoding
            Try
                Return System.Text.Encoding.GetEncoding(preferredCodePage)
            Catch
            End Try
            If fallbackCodePage > 0 Then
                Try
                    Return System.Text.Encoding.GetEncoding(fallbackCodePage)
                Catch
                End Try
            End If
            Return System.Text.Encoding.UTF8
        End Function

        Public Function GetLocalUserDataDir(Optional ByVal subFolder As String = "") As String
            Dim baseDir As String = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "iBMSC")
            If Not String.IsNullOrEmpty(subFolder) Then
                baseDir = Path.Combine(baseDir, subFolder)
            End If
            Try
                If Not Directory.Exists(baseDir) Then Directory.CreateDirectory(baseDir)
            Catch
                baseDir = Path.GetTempPath()
            End Try
            Return baseDir
        End Function

        Public Function IsDirectoryWritable(ByVal dirPath As String) As Boolean
            If String.IsNullOrWhiteSpace(dirPath) OrElse Not Directory.Exists(dirPath) Then Return False
            Dim probePath As String = Path.Combine(dirPath, ".ibmsc_write_probe_" & Guid.NewGuid().ToString("N") & ".tmp")
            Try
                Using fs As New FileStream(probePath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose)
                End Using
                Return True
            Catch
                Return False
            End Try
        End Function

        Public Function ResolveWritableDirectory(ByVal preferredDir As String, Optional ByVal fallbackSubFolder As String = "") As String
            If IsDirectoryWritable(preferredDir) Then Return preferredDir
            Return GetLocalUserDataDir(fallbackSubFolder)
        End Function

        Public Function RandomFileName(ByVal extWithDot As String) As String
            Dim tempDir As String = Path.GetTempPath()
            Dim candidate As String
            Do
                candidate = Path.Combine(tempDir, "iBMSC_" & Guid.NewGuid().ToString("N") & extWithDot)
            Loop While File.Exists(candidate) OrElse Directory.Exists(candidate)
            Return candidate
        End Function

        ''' <param name="xH">Hue (0-359)</param>
        ''' <param name="xS">Saturation (0-1000)</param>
        ''' <param name="xL">Lightness (0-1000)</param>
        ''' <param name="xA">Alpha (0-255)</param>
        Public Function HSL2RGB(ByVal xH As Integer, ByVal xS As Integer, ByVal xL As Integer, Optional ByVal xA As Integer = 255) As Color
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

        Public Function FontToString(ByVal xFont As Font) As String
            Return xFont.FontFamily.Name & "," & xFont.Size & "," & CInt(xFont.Style)
        End Function

        Private InstalledFontNamesCache As HashSet(Of String) = Nothing
        Private ReadOnly InstalledFontCacheLock As New Object()

        Public Function isFontInstalled(ByVal f As String) As Boolean
            If String.IsNullOrWhiteSpace(f) Then Return False
            SyncLock InstalledFontCacheLock
                If InstalledFontNamesCache Is Nothing Then
                    Dim names As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                    Using xFontCollection As New Drawing.Text.InstalledFontCollection()
                        For Each ff As FontFamily In xFontCollection.Families
                            names.Add(ff.Name)
                        Next
                    End Using
                    InstalledFontNamesCache = names
                End If
                Return InstalledFontNamesCache.Contains(f.Trim())
            End SyncLock
        End Function


        Public Function StringToFont(ByVal xStr As String, ByVal xDefault As Font) As Font
            If String.IsNullOrWhiteSpace(xStr) Then Return xDefault
            Dim xLine() As String = Split(xStr, ",")
            If UBound(xLine) = 2 Then
                Try
                    Dim xFontStyle As System.Drawing.FontStyle = CType(CInt(Val(xLine(2))), System.Drawing.FontStyle)
                    Dim xSize As Single = CSng(Val(xLine(1)))
                    If xSize <= 0.0F Then Return xDefault
                    Return New Font(xLine(0).Trim(), xSize, xFontStyle, GraphicsUnit.Pixel)
                Catch ex As Exception
                    Return xDefault
                End Try
            Else
                Return xDefault
            End If
        End Function

        Public Function ArrayToString(ByVal xInt() As Integer) As String
            Dim xStr As String = ""
            For xI1 As Integer = 0 To UBound(xInt)
                xStr &= xInt(xI1).ToString & IIf(xI1 = UBound(xInt), "", ",")
            Next
            Return xStr
        End Function

        Public Function ArrayToString(ByVal xBool() As Boolean) As String
            Dim xStr As String = ""
            For xI1 As Integer = 0 To UBound(xBool)
                xStr &= CInt(xBool(xI1)).ToString & IIf(xI1 = UBound(xBool), "", ",")
            Next
            Return xStr
        End Function

        Public Function ArrayToString(ByVal xColor() As Color) As String
            Dim xStr As String = ""
            For xI1 As Integer = 0 To UBound(xColor)
                xStr &= xColor(xI1).ToArgb.ToString & IIf(xI1 = UBound(xColor), "", ",")
            Next
            Return xStr
        End Function

        Public Function StringToArrayInt(ByVal xStr As String) As Integer()
            Dim xL() As String = Split(xStr, ",")
            Dim xInt(UBound(xL)) As Integer
            For xI1 As Integer = 0 To UBound(xInt)
                xInt(xI1) = Val(xL(xI1))
            Next
            Return xInt
        End Function

        Public Function StringToArrayBool(ByVal xStr As String) As Boolean()
            Dim xL() As String = Split(xStr, ",")
            Dim xBool(UBound(xL)) As Boolean
            For xI1 As Integer = 0 To UBound(xBool)
                xBool(xI1) = CBool(Val(xL(xI1)))
            Next
            Return xBool
        End Function

        Public Function GetDenominator(ByVal a As Double, Optional ByVal maxDenom As Long = &H7FFFFFFF) As Long
            Dim m00 As Long = 1
            Dim m01 As Long = 0
            Dim m10 As Long = 0
            Dim m11 As Long = 1
            Dim x As Double = a
            Dim ai As Long = Int(x)

            Do While m10 * ai + m11 <= maxDenom
                Dim t As Long
                t = m00 * ai + m01
                m01 = m00
                m00 = t
                t = m10 * ai + m11
                m11 = m10
                m10 = t

                If x = CDbl(ai) Then Exit Do
                x = 1 / (x - ai)

                If x > CDbl(&H7FFFFFFFFFFFFFFF) Then Exit Do
                ai = Int(x)
            Loop

            Return m10
        End Function


        Public Function IsBase36(str As String) As Boolean
            If String.IsNullOrEmpty(str) Then Return False
            For i As Integer = 0 To str.Length - 1
                Dim ch As Char = str.Chars(i)
                Dim code As Integer = AscW(ch)
                Dim isDigit As Boolean = (code >= 48 AndAlso code <= 57)
                Dim isUpper As Boolean = (code >= 65 AndAlso code <= 90)
                Dim isLower As Boolean = (code >= 97 AndAlso code <= 122)
                If Not (isDigit OrElse isUpper OrElse isLower) Then Return False
            Next
            Return True
        End Function

    End Module
End Namespace
