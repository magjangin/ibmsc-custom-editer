Namespace My

    Partial Friend Class MyApplication

        Private Sub MyApplication_Shutdown(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Shutdown

        End Sub

        Private Sub MyApplication_Startup(ByVal sender As Object, ByVal e As Microsoft.VisualBasic.ApplicationServices.StartupEventArgs) Handles Me.Startup

        End Sub

        Private Sub MyApplication_UnhandledException(ByVal sender As Object, ByVal e As Microsoft.VisualBasic.ApplicationServices.UnhandledExceptionEventArgs) Handles Me.UnhandledException
            Dim xRes As MsgBoxResult = MsgBox("An unhandled exception has occurred in the application: " & vbCrLf &
                                       e.Exception.Message & vbCrLf &
                                       vbCrLf &
                                       "Click Yes to save a back-up, click No otherwise, or click Cancel to ignore this exception and continue.",
                                       MsgBoxStyle.YesNoCancel + MsgBoxStyle.Critical,
                                       "Unhandled Exception")
            If xRes = MsgBoxResult.Cancel Then e.ExitApplication = False
            If xRes = MsgBoxResult.Yes Then
                Dim xDate As Date = DateTime.Now
                Dim fileBase As String = String.Format("AutoSave_{0}_{1}_{2}_{3}_{4}_{5}_{6}.IBMSC",
                                                       xDate.Year, xDate.Month, xDate.Day,
                                                       xDate.Hour, xDate.Minute, xDate.Second, xDate.Millisecond)
                Dim targetDir As String = iBMSC.Editor.Functions.ResolveWritableDirectory(My.Application.Info.DirectoryPath, "AutoSave")
                Dim fullBackupPath As String = System.IO.Path.Combine(targetDir, fileBase)
                Try
                    MainWindow.ExceptionSave(fullBackupPath)
                    MsgBox("A back-up has been saved to " & fullBackupPath, MsgBoxStyle.Information)
                Catch ex As Exception
                    Try
                        Dim emergencyPath As String = System.IO.Path.Combine(System.IO.Path.GetTempPath(), fileBase)
                        MainWindow.ExceptionSave(emergencyPath)
                        MsgBox("A back-up has been saved to " & emergencyPath, MsgBoxStyle.Information)
                    Catch ex2 As Exception
                        MsgBox("Failed to save back-up: " & ex2.Message, MsgBoxStyle.Critical)
                    End Try
                End Try
            End If
        End Sub
    End Class

End Namespace

