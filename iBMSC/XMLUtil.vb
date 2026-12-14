Imports System.Globalization

Module XMLUtil
    Public Sub XMLWriteValue(ByVal w As XmlTextWriter, ByVal local As String, ByVal val As String)
        w.WriteStartElement(local)
        w.WriteAttributeString("Value", Editor.WriteDecimalWithDot(val))
        w.WriteEndElement()
    End Sub

    Public Sub XMLLoadAttribute(ByVal s As String, ByRef v As String)
        If String.IsNullOrEmpty(s) Then Exit Sub
        v = s
    End Sub
    Public Sub XMLLoadAttribute(ByVal s As String, ByRef v As Boolean)
        If String.IsNullOrWhiteSpace(s) Then Exit Sub
        Dim parsed As Boolean
        If Boolean.TryParse(s.Trim(), parsed) Then
            v = parsed
        Else
            Dim intVal As Integer
            If Integer.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, intVal) Then
                v = (intVal <> 0)
            End If
        End If
    End Sub
    Public Sub XMLLoadAttribute(ByVal s As String, ByRef v As Integer)
        If String.IsNullOrWhiteSpace(s) Then Exit Sub
        Dim parsed As Integer
        If Integer.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, parsed) Then
            v = parsed
        Else
            Dim dbl As Double
            If TryParseInvariantDouble(s, dbl) AndAlso dbl >= Integer.MinValue AndAlso dbl <= Integer.MaxValue Then
                v = CInt(Math.Round(dbl))
            End If
        End If
    End Sub
    Public Sub XMLLoadAttribute(ByVal s As String, ByRef v As Single)
        If String.IsNullOrWhiteSpace(s) Then Exit Sub
        Dim parsed As Double
        If TryParseInvariantDouble(s, parsed) AndAlso Not Double.IsNaN(parsed) AndAlso Not Double.IsInfinity(parsed) Then
            v = CSng(parsed)
        End If
    End Sub
    Public Sub XMLLoadAttribute(ByVal s As String, ByRef v As Double)
        If String.IsNullOrWhiteSpace(s) Then Exit Sub
        Dim parsed As Double
        If TryParseInvariantDouble(s, parsed) AndAlso Not Double.IsNaN(parsed) AndAlso Not Double.IsInfinity(parsed) Then
            v = parsed
        End If
    End Sub
    Public Sub XMLLoadAttribute(ByVal s As String, ByRef v As Long)
        If String.IsNullOrWhiteSpace(s) Then Exit Sub
        Dim parsed As Long
        If Long.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, parsed) Then
            v = parsed
        End If
    End Sub
    Public Sub XMLLoadAttribute(ByVal s As String, ByRef v As Decimal)
        If String.IsNullOrWhiteSpace(s) Then Exit Sub
        Dim normalized As String = s.Trim().Replace(","c, "."c)
        Dim parsed As Decimal
        If Decimal.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, parsed) Then
            v = parsed
        End If
    End Sub
    Public Sub XMLLoadAttribute(ByVal s As String, ByRef v As Color)
        If String.IsNullOrWhiteSpace(s) Then Exit Sub
        Dim argb As Integer
        If Integer.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, argb) Then
            v = Color.FromArgb(argb)
        End If
    End Sub

    Private Function TryParseInvariantDouble(ByVal s As String, ByRef result As Double) As Boolean
        If String.IsNullOrWhiteSpace(s) Then Return False
        Dim trimmed As String = s.Trim()
        If Double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, result) Then
            Return True
        End If
        Return Double.TryParse(trimmed.Replace(","c, "."c), NumberStyles.Float, CultureInfo.InvariantCulture, result)
    End Function

    Public Sub XMLLoadElementValue(ByVal n As XmlElement, ByRef v As Integer)
        If n Is Nothing Then Exit Sub
        XMLLoadAttribute(n.GetAttribute("Value"), v)
    End Sub
    Public Sub XMLLoadElementValue(ByVal n As XmlElement, ByRef v As Single)
        If n Is Nothing Then Exit Sub
        XMLLoadAttribute(n.GetAttribute("Value"), v)
    End Sub
    Public Sub XMLLoadElementValue(ByVal n As XmlElement, ByRef v As Color)
        If n Is Nothing Then Exit Sub
        XMLLoadAttribute(n.GetAttribute("Value"), v)
    End Sub
End Module
