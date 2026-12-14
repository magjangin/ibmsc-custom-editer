Imports iBMSC.Editor

Module BMS
    Public Function IsChannelLongNote(ByVal I As String) As Boolean
        Dim xI As Integer = CInt(Val(I))
        Return xI >= 50 And xI < 90
    End Function

    Public Function IsChannelHidden(ByVal I As String) As Boolean
        Dim xI As Integer = CInt(Val(I))
        Return (xI >= 30 And xI < 50) Or (xI >= 70 And xI < 90)
    End Function

    Private Const LandmineStart As Integer = 468 ' C36to10("D0")
    Private Const LandmineEnd As Integer = 539   ' C36to10("EZ")

    Public Function IsChannelLandmine(ByVal I As String) As Boolean
        If String.IsNullOrEmpty(I) Then Return False
        Dim xI As Integer = C36to10(I)
        Return xI > LandmineStart AndAlso xI < LandmineEnd
    End Function
End Module
