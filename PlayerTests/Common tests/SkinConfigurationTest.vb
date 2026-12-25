Imports System.IO
Imports System.Text.RegularExpressions
Imports System.Windows.Markup
Imports System.Windows.Media
Imports WpfResources


<TestClass>
<TestCategory("Skins")>
Public Class SkinConfigurationTest

#Region " Constants "

    Private Shared ReadOnly DefaultMarkColor As Color = Color.FromRgb(&HFF, &H7A, &HE0)

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub PlayFromMarkColor_New_DefaultPink()
        Assert.AreEqual(DefaultMarkColor, New SkinConfiguration().PlayFromMarkColor)
    End Sub


    <TestMethod>
    <DataRow("DarkSkin", "#FFFF7AE0")>
    <DataRow("Rainbow", "#FFFF2BD0")>
    <DataRow("Black and white", "#FF909090")>
    Public Sub PlayFromMarkColor_SkinFile_Ok(skinName As String, expected As String)
        Dim skin = ParseSkin(File.ReadAllText(SkinFilePath(skinName)))

        Assert.AreEqual(CType(ColorConverter.ConvertFromString(expected), Color), skin.PlayFromMarkColor)
    End Sub


    <TestMethod>
    Public Sub PlayFromMarkColor_OldSkinFile_DefaultPink()
        Dim fileText = File.ReadAllText(SkinFilePath("Black and white"))
        Dim oldText = Regex.Replace(fileText, "\s*PlayFromMarkColor=""[^""]*""", String.Empty)
        Assert.AreNotEqual(fileText, oldText)

        Dim skin = ParseSkin(oldText)

        Assert.AreEqual(DefaultMarkColor, skin.PlayFromMarkColor)
        Assert.AreEqual(Colors.White, skin.PlayIndicatorColor)
    End Sub


    <TestMethod>
    Public Sub PlayFromMarkColor_SaveAndRead_Kept()
        Dim saved As New SkinConfiguration() With {.PlayFromMarkColor = Color.FromRgb(1, 2, 3)}
        Dim bytes As Byte()

        Using strm As New MemoryStream()
            saved.Save(strm)
            bytes = strm.ToArray()
        End Using

        Dim xml = System.Text.Encoding.UTF8.GetString(bytes)
        StringAssert.Contains(xml, "PlayFromMarkColor=""#FF010203""")
        Assert.AreEqual(saved.PlayFromMarkColor, ParseSkin(xml).PlayFromMarkColor)
    End Sub


    <TestMethod>
    <DataRow("DarkSkin")>
    <DataRow("Rainbow")>
    <DataRow("Black and white")>
    Public Sub DisabledTextColor_SkinFile_DiffersFromMainText(skinName As String)
        Dim skin = ParseSkin(File.ReadAllText(SkinFilePath(skinName)))

        Assert.AreNotEqual(skin.MainTextColor, skin.DisabledTextColor)
    End Sub

#End Region


#Region " Utility "

    ' Reads a skin as SkinConfiguration.Load does, without its message box on failure.
    Private Shared Function ParseSkin(text As String) As SkinConfiguration
        Return CType(XamlReader.Parse(text), SkinConfiguration)
    End Function


    ' The skin file shipped with the player, found from the test's folder up to the solution.
    Private Shared Function SkinFilePath(skinName As String) As String
        Dim dir As New DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory)

        While dir IsNot Nothing AndAlso Not File.Exists(Path.Combine(dir.FullName, "NextPlayer.sln"))
            dir = dir.Parent
        End While

        If dir Is Nothing Then Throw New DirectoryNotFoundException("NextPlayer.sln not found above the test folder")

        Return Path.Combine(dir.FullName, "NextPlayer", "Resources", "Skins", skinName & ".tps")
    End Function

#End Region

End Class
