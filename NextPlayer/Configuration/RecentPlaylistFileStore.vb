Imports System.Configuration
Imports System.IO
Imports System.Threading
Imports System.Xml.Serialization
Imports Common
Imports Serilog


''' <summary>
''' The recent playlists in an XML file of their own, beside the user settings of the player.
''' </summary>
''' <remarks>
''' Any thread; the player uses it on the UI thread. A change opens the file for itself (no sharing), reads it,
''' applies the change, writes it and closes it, so two players never lose each other's entries; a file another player
''' holds is waited for a few times. A file that cannot be understood counts as empty (it is overwritten by the next
''' change); a problem is logged once per store.
''' </remarks>
Public Class RecentPlaylistFileStore
    Implements IRecentPlaylistStore

#Region " Constants "

    ''' <summary>
    ''' The name of the file.
    ''' </summary>
    Public Const FileName = "RecentPlaylists.xml"


    ''' <summary>
    ''' Error codes (the low word of the HRESULT) of a file another process has open: sharing and lock violation.
    ''' </summary>
    Private Shared ReadOnly LockedErrorCodes As Integer() = {32, 33}

#End Region


#Region " Fields "

    ''' <summary>
    ''' The serializer of the list (cached: one with a root override is built anew on each construction).
    ''' </summary>
    Private Shared ReadOnly sSerializer As New XmlSerializer(GetType(List(Of RecentPlaylist)), New XmlRootAttribute("RecentPlaylists"))


    Private ReadOnly mFilePath As String


    Private ReadOnly mRetryCount As Integer


    Private ReadOnly mRetryDelay As TimeSpan


    ''' <summary>
    ''' Whether a problem with the file was logged already.
    ''' </summary>
    Private mIsProblemLogged As Boolean

#End Region


#Region " Properties "

    ''' <summary>
    ''' The full path of the file.
    ''' </summary>
    Public ReadOnly Property FilePath As String
        Get
            Return mFilePath
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    ''' <param name="filePath">The full path of the file; its folder is created when needed</param>
    ''' <param name="retryCount">How often a file another player holds is tried again</param>
    ''' <param name="retryDelay">The wait before each new try</param>
    Public Sub New(filePath As String, Optional retryCount As Integer = 10, Optional retryDelay As TimeSpan? = Nothing)
        mFilePath = filePath
        mRetryCount = retryCount
        mRetryDelay = If(retryDelay, TimeSpan.FromMilliseconds(20))
    End Sub

#End Region


#Region " IRecentPlaylistStore implementation "

    Public ReadOnly Property Exists As Boolean Implements IRecentPlaylistStore.Exists
        Get
            Return File.Exists(mFilePath)
        End Get
    End Property


    Public Function Read() As List(Of RecentPlaylist) Implements IRecentPlaylistStore.Read
        Try
            Using strm = Open(FileMode.Open, FileAccess.Read, FileShare.Read)
                Return Deserialize(strm)
            End Using

        Catch ex As Exception When TypeOf ex Is FileNotFoundException OrElse TypeOf ex Is DirectoryNotFoundException
            Return New List(Of RecentPlaylist)()

        Catch ex As Exception When IsFileProblem(ex)
            LogProblem(ex, "read")
            Return Nothing
        End Try
    End Function


    Public Function Change(apply As Action(Of List(Of RecentPlaylist))) As List(Of RecentPlaylist) Implements IRecentPlaylistStore.Change
        Try
            Directory.CreateDirectory(Path.GetDirectoryName(mFilePath))

            Using strm = Open(FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None)
                Dim entries = If(strm.Length > 0, Deserialize(strm), New List(Of RecentPlaylist)())
                apply(entries)

                strm.SetLength(0)
                sSerializer.Serialize(strm, entries)

                Return entries
            End Using

        Catch ex As Exception When IsFileProblem(ex)
            LogProblem(ex, "written")
            Return Nothing
        End Try
    End Function

#End Region


#Region " API "

    ''' <summary>
    ''' The file of the recent playlists of this player: beside the version folders of its user settings, so that a
    ''' new version keeps the list and a copy of the player elsewhere has a list of its own.
    ''' </summary>
    ''' <remarks>
    ''' The user settings are in <c>&lt;company&gt;\&lt;exe&gt;_Url_&lt;hash of the exe path&gt;\&lt;version&gt;\user.config</c>
    ''' under the local application data. When their path cannot be found, a folder of the player there.
    ''' </remarks>
    Public Shared Function GetDefaultPath() As String
        Try
            Dim userConfig = System.Configuration.ConfigurationManager.OpenExeConfiguration(
                ConfigurationUserLevel.PerUserRoamingAndLocal).FilePath
            Dim exeFolder = Path.GetDirectoryName(Path.GetDirectoryName(userConfig))

            Return Path.Combine(exeFolder, FileName)

        Catch ex As ConfigurationErrorsException
            Dim localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)

            Return Path.Combine(localData, "NexT Player", FileName)
        End Try
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' Open the file; while another process has it open, wait and try again, at most <see cref="mRetryCount"/> times.
    ''' </summary>
    Private Function Open(mode As FileMode, access As FileAccess, share As FileShare) As FileStream
        For attempt = 1 To mRetryCount
            Try
                Return New FileStream(mFilePath, mode, access, share)

            Catch ex As IOException When IsLocked(ex)
                Thread.Sleep(mRetryDelay)
            End Try
        Next

        Return New FileStream(mFilePath, mode, access, share)
    End Function


    ''' <summary>
    ''' The entries in the stream; empty (and logged) when the stream holds no list of them.
    ''' </summary>
    Private Function Deserialize(strm As Stream) As List(Of RecentPlaylist)
        Try
            Dim entries = TryCast(sSerializer.Deserialize(strm), List(Of RecentPlaylist))

            Return If(entries, New List(Of RecentPlaylist)())

        Catch ex As InvalidOperationException
            LogProblem(ex, "understood, it is taken as empty")
            Return New List(Of RecentPlaylist)()
        End Try
    End Function


    ''' <summary>
    ''' Whether the exception says that another process has the file open.
    ''' </summary>
    Private Shared Function IsLocked(ex As IOException) As Boolean
        Return LockedErrorCodes.Contains(ex.HResult And &HFFFF)
    End Function


    ''' <summary>
    ''' Whether the exception is one of a file that cannot be used (missing rights, locked too long, a broken disk).
    ''' </summary>
    Private Shared Function IsFileProblem(ex As Exception) As Boolean
        Return TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
    End Function


    ''' <summary>
    ''' Log the first problem with the file; later ones are left out.
    ''' </summary>
    Private Sub LogProblem(ex As Exception, what As String)
        If mIsProblemLogged Then Return

        mIsProblemLogged = True
        InterfaceMapper.GetImplementation(Of ILogger)(True)?.Warning(
            ex, "Recent playlists: '{File}' could not be {What}.", mFilePath, what)
    End Sub

#End Region

End Class
