' Hindleware
' Copyright (c) 2025-27 eric hindle
' All rights reserved.
'
' Author Eric Hindle
'

Imports System.Environment
Imports System.IO
Imports System.IO.Compression
Imports System.Reflection
Imports HindlewareLib.Logging

Public NotInheritable Class FrmStartUp
#Region "variables"
#End Region
#Region "form control handlers"
    Private Sub FrmStartUp_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Dim isOK As Boolean = True
        ShowInTaskbar = True
        If Not String.IsNullOrEmpty(My.Application.Info.Title) Then
            ApplicationTitle.Text = My.Application.Info.Title
            LblCompany.Text = String.Format(LblCompany.Text, My.Application.Info.CompanyName)
        Else
            ApplicationTitle.Text = System.IO.Path.GetFileNameWithoutExtension(My.Application.Info.Title)
        End If
        Version.Text = System.String.Format(Version.Text, My.Application.Info.Version.Major, My.Application.Info.Version.Minor, My.Application.Info.Version.Build, My.Application.Info.Version.Revision)
        Copyright.Text = My.Application.Info.Copyright
        InitialiseSettings()
        InitialiseApplication()
        InitialiseLogging()
        If oDatabaseFolder.Exists Then
            My.Settings.isInstallationComplete = True
            My.Settings.Save()
        End If
        If Not My.Settings.isInstallationComplete Then
            isOK = CompleteInstallation()
        End If
        If isOK Then
            CreateMissingFolders()
            Timer1.Enabled = True
        Else
            MsgBox("Problem initialising the application", MsgBoxStyle.Critical, "Error")
            Close()
        End If
    End Sub
    Private Sub FrmStartUp_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
        If My.Settings.isInstallationComplete Then
            LogUtil.LogInfo("Application Closing", MyBase.Name)
        Else
            LogUtil.LogInfo("Installation Not Complete", MyBase.Name)
        End If
    End Sub
    Private Sub Timer1_Tick(sender As Object, e As EventArgs) Handles Timer1.Tick
        Timer1.Enabled = False
        EnterApplication()
    End Sub

#End Region
#Region "subroutines"
    Private Sub InitialiseApplication()
        SetStandardPaths()
        SaveFolderSettings()
    End Sub
    Private Sub SetStandardPaths()
        oApplicationFolder = My.Application.Info.DirectoryPath
        oApplicationInstallationDataFolder = Path.Combine(oApplicationFolder, My.Resources.INSTALLATION_DATA_FOLDER)
        oInstallationDesignPath = Path.Combine(oApplicationInstallationDataFolder, "DesignInstallation")
        oInstallationMotifPath = Path.Combine(oInstallationDesignPath, "Motifs")
        oApplicationDataFolder = Path.Combine(GetFolderPath(SpecialFolder.LocalApplicationData), Path.Combine(My.Application.Info.CompanyName, My.Application.Info.ProductName))
        oDatabaseFolder = New DirectoryInfo(Path.Combine(oApplicationDataFolder, "Data"))
        oLogFolder = Path.Combine(oApplicationDataFolder, "Logs")
        oDataFolderPath = oDatabaseFolder.FullName
        oDataArchiveFolderName = Path.Combine(oDataFolderPath, "Archive")
        oDailyArchivePath = Path.Combine(oDataArchiveFolderName, "DailyDataHistory")
        oBackupFolderPath = Path.Combine(oApplicationDataFolder, "Backup")
        oZipFolderPath = Path.Combine(oApplicationDataFolder, "ZipWorkFile")
        oImageFolderName = Path.Combine(oApplicationDataFolder, "Images")
        oDesignFolderName = Path.Combine(oApplicationDataFolder, "Designs")
        oMotifFolderName = Path.Combine(oDesignFolderName, "Motifs")
        oDesignArchiveFolderName = Path.Combine(oDesignFolderName, "Archive")
    End Sub
    Private Sub SaveFolderSettings()
        My.Settings.DataPath = oDatabaseFolder.FullName
        My.Settings.LogPath = oLogFolder
        My.Settings.ApplicationPath = oApplicationFolder
        My.Settings.BackupFolderPath = oBackupFolderPath
        My.Settings.ZipTempFolder = oZipFolderPath
        My.Settings.ImagePath = oImageFolderName
        My.Settings.DesignFilePath = oDesignFolderName
        My.Settings.Save()
    End Sub

    Public Function CompleteInstallation() As Boolean
        LogUtil.LogInfo("Completing installation", MethodBase.GetCurrentMethod.Name)
        Dim isOk As Boolean = True
        CreateMissingFolders()
        Try
            Dim oToFolder As String = My.Settings.DataPath
            Dim oToDesignFolder As String = My.Settings.DesignFilePath
            Dim oToMotifFolder As String = Path.Combine(My.Settings.DesignFilePath, "Motifs")
            InstallDataArchive(oApplicationInstallationDataFolder, oToFolder)
            InstallSampleDesign(oInstallationDesignPath, oToDesignFolder)
            InstallSampleDesign(oInstallationMotifPath, oToMotifFolder)
            My.Settings.isInstallationComplete = True
            My.Settings.Save()
            LogUtil.LogInfo("Installation complete", MethodBase.GetCurrentMethod.Name)
        Catch ex As ArgumentException
            isOk = False
            MsgBox(ex.Message, MsgBoxStyle.Exclamation, ex.ParamName & " error")
        End Try
        Return isOk
    End Function
    Private Sub InstallSampleDesign(pFromFolder As String, pToFolder As String)
        LogUtil.LogInfo("Installing sample files", MethodBase.GetCurrentMethod.Name)
        LogUtil.LogInfo("From folder " & pFromFolder, MethodBase.GetCurrentMethod.Name)
        LogUtil.LogInfo("To Folder " & pToFolder, MethodBase.GetCurrentMethod.Name)
        Dim fileList As IReadOnlyCollection(Of String) = My.Computer.FileSystem.GetFiles(pFromFolder)
        For Each _filename As String In fileList
            Dim _file As String = Path.GetFileName(_filename)
            LogUtil.LogInfo("File : " & _file, MethodBase.GetCurrentMethod.Name)
            Dim _fromFile As String = Path.Combine(pFromFolder, _file)
            Dim _toFile As String = Path.Combine(pToFolder, _file)
            LogUtil.LogInfo("Copying " & _fromFile & " to " & _toFile, MethodBase.GetCurrentMethod.Name)
            TryCopyFile(_fromFile, _toFile, True)
        Next
    End Sub
    Private Sub InstallDataArchive(pFromFolder As String, pToFolder As String)
        LogUtil.LogInfo("Unpacking Data File", MethodBase.GetCurrentMethod.Name)
        LogUtil.LogInfo("From folder " & pFromFolder, MethodBase.GetCurrentMethod.Name)
        LogUtil.LogInfo("To Folder " & pToFolder, MethodBase.GetCurrentMethod.Name)
        Dim oDataFileName As String = Path.Combine(pFromFolder, My.Resources.INSTALLATION_DATA_FILE)
        If My.Computer.FileSystem.FileExists(oDataFileName) = True Then
            Try
                Using _archiveFile As ZipArchive = ZipFile.OpenRead(oDataFileName)
                    For Each _entry As ZipArchiveEntry In _archiveFile.Entries
                        If _entry.Name.EndsWith(DATA_EXT) Then
                            _entry.ExtractToFile(Path.Combine(pToFolder, _entry.Name), True)
                            LogUtil.LogInfo("Installed " & _entry.Name, MethodBase.GetCurrentMethod.Name)
                        End If
                    Next
                End Using
            Catch ex As Exception When (TypeOf ex Is ArgumentException _
                                OrElse TypeOf ex Is PathTooLongException _
                                OrElse TypeOf ex Is DirectoryNotFoundException _
                                OrElse TypeOf ex Is IOException _
                                OrElse TypeOf ex Is UnauthorizedAccessException _
                                OrElse TypeOf ex Is InvalidDataException _
                                OrElse TypeOf ex Is NotSupportedException _
                                OrElse TypeOf ex Is ObjectDisposedException)
                ShowCriticalError("A problem has occurred. Application cannot continue.", New ApplicationException("Data file not installed."), MyBase.Name)
                Throw New ApplicationException("Error unpacking Cross Stitch Studio application data archive." & vbCrLf _
                                               & "Check for " & oDataFileName & " and re-install if necessary.")
            End Try
        Else
            ShowCriticalError("A problem has occurred. Application cannot continue.", New ApplicationException("Expected data archive not found."), MyBase.Name)
            Throw New ApplicationException("Cross Stitch Studio application data archive file does not exist." & vbCrLf _
                                               & "Check for " & oDataFileName & " and re-install if necessary.")
        End If
    End Sub
    Private Sub EnterApplication()
        Hide()
        oMainForm = New FrmProject
        oMainForm.Show()
    End Sub
#End Region
End Class
