Imports System.IO
Imports System.Text
Imports System.Text.RegularExpressions
Imports System.Windows.Markup
Imports System.Windows.Media
Imports NextPlayer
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
    <DataRow("Black and white", "#FFFFFFFF")>
    <DataRow("Light", "#FFB5318A")>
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
    <DataRow("Light")>
    Public Sub DisabledTextColor_SkinFile_DiffersFromMainText(skinName As String)
        Dim skin = ParseSkin(File.ReadAllText(SkinFilePath(skinName)))

        Assert.AreNotEqual(skin.MainTextColor, skin.DisabledTextColor)
    End Sub


    <TestMethod>
    <DataRow("DarkSkin")>
    <DataRow("Rainbow")>
    <DataRow("Black and white")>
    <DataRow("Light")>
    Public Sub SkinLoad_ShippedSkin_NothingIgnored(skinName As String)
        Dim ignored As IList(Of String) = Nothing

        LoadSkin(File.ReadAllText(SkinFilePath(skinName)), ignored)

        Assert.AreEqual(0, ignored.Count)
    End Sub


    <TestMethod>
    Public Sub SkinLoad_ShippedSkin_NewColoursRead()
        Dim ignored As IList(Of String) = Nothing

        Dim skin = LoadSkin(File.ReadAllText(SkinFilePath("DarkSkin")), ignored)

        Assert.AreEqual(CType(ColorConverter.ConvertFromString("#FF6FA3FF"), Color), skin.TimelineColor)
        Assert.AreEqual(CType(ColorConverter.ConvertFromString("#FF76D672"), Color), skin.DelayReferenceColor)
        Assert.AreEqual(CType(ColorConverter.ConvertFromString("#FF63C9C0"), Color), skin.EffectTargetColor)
        Assert.AreEqual(CType(ColorConverter.ConvertFromString("#FFEF8316"), Color), skin.SwitchColor)
        Assert.AreEqual(CType(ColorConverter.ConvertFromString("#FF403E3B"), Color), skin.MarkButtonColor)
    End Sub


    <TestMethod>
    Public Sub SkinLoad_UnknownAttribute_Ignored()
        Dim text = File.ReadAllText(SkinFilePath("Black and white")).Replace("<SkinConfiguration", "<SkinConfiguration NoSuchColor=""#FF010203""")
        Dim ignored As IList(Of String) = Nothing

        Dim skin = LoadSkin(text, ignored)

        CollectionAssert.AreEqual(New String() {"NoSuchColor"}, ignored.ToArray())
        Assert.AreEqual(Colors.Black, skin.MainBackgroundColor)
        Assert.AreEqual(Colors.White, skin.PlayIndicatorColor)
    End Sub


    <TestMethod>
    Public Sub SkinLoad_UnreadableValue_DefaultKept()
        Dim fileText = File.ReadAllText(SkinFilePath("Black and white"))
        Dim text = fileText.Replace(vbTab & "FrameColor=""#FFFFFFFF""", vbTab & "FrameColor=""no colour""")
        Assert.AreNotEqual(fileText, text)
        Dim ignored As IList(Of String) = Nothing

        Dim skin = LoadSkin(text, ignored)

        CollectionAssert.AreEqual(New String() {"FrameColor"}, ignored.ToArray())
        Assert.AreEqual(New SkinConfiguration().FrameColor, skin.FrameColor)
        Assert.AreEqual(Colors.White, skin.MainTextColor)
    End Sub


    <TestMethod>
    Public Sub SkinLoad_MissingColour_DefaultOfNewSkin()
        Dim fileText = File.ReadAllText(SkinFilePath("Black and white"))
        Dim text = Regex.Replace(fileText, "\s+FrameColor=""[^""]*""", String.Empty)
        Assert.AreNotEqual(fileText, text)
        Dim ignored As IList(Of String) = Nothing

        Dim skin = LoadSkin(text, ignored)

        Assert.AreEqual(0, ignored.Count)
        Assert.AreEqual(New SkinConfiguration().FrameColor, skin.FrameColor)
        Assert.AreEqual(Colors.White, skin.SelectedFrameColor)
    End Sub


    <TestMethod>
    Public Sub SkinLoad_OldFile_NewColoursFromOldPlaces()
        Dim text = File.ReadAllText(SkinFilePath("Rainbow"))

        For Each name In New String() {"TimelineColor", "DelayReferenceColor", "EffectTargetColor", "SwitchColor", "MarkButtonColor"}
            Dim reduced = Regex.Replace(text, "\s+" & name & "=""[^""]*""", String.Empty)
            Assert.AreNotEqual(text, reduced)
            text = reduced
        Next

        Dim ignored As IList(Of String) = Nothing

        Dim skin = LoadSkin(text, ignored)

        Assert.AreEqual(skin.AttentionColor, skin.TimelineColor)
        Assert.AreEqual(skin.ActionButtonBackgroundColor, skin.DelayReferenceColor)
        Assert.AreEqual(skin.EffectButtonBackgroundColor, skin.EffectTargetColor)
        Assert.AreEqual(skin.ActionButtonBackgroundColor, skin.SwitchColor)
        Assert.AreEqual(skin.SecondaryActionButtonColor, skin.MarkButtonColor)
        Assert.AreEqual(CType(ColorConverter.ConvertFromString("#FFFF0004"), Color), skin.TimelineColor)
        Assert.AreEqual(CType(ColorConverter.ConvertFromString("#FF704378"), Color), skin.MarkButtonColor)
    End Sub


    <TestMethod>
    Public Sub PlaceholderText_New_FadedItalic()
        Dim skin As New SkinConfiguration()

        Assert.AreEqual(skin.DisabledTextColor, skin.PlaceholderTextColor)
        Assert.AreEqual(System.Windows.FontStyles.Italic, skin.PlaceholderFontStyle)
        Assert.AreEqual(System.Windows.FontWeights.Normal, skin.PlaceholderFontWeight)
    End Sub


    <TestMethod>
    <DataRow("DarkSkin")>
    <DataRow("Rainbow")>
    <DataRow("Black and white")>
    <DataRow("Light")>
    Public Sub PlaceholderTextColor_SkinFile_EqualsDisabledText(skinName As String)
        Dim ignored As IList(Of String) = Nothing

        Dim skin = LoadSkin(File.ReadAllText(SkinFilePath(skinName)), ignored)

        Assert.AreEqual(skin.DisabledTextColor, skin.PlaceholderTextColor)
        Assert.AreEqual(System.Windows.FontStyles.Italic, skin.PlaceholderFontStyle)
    End Sub


    <TestMethod>
    Public Sub SkinLoad_OldFile_PlaceholderFromDisabledText()
        Dim text = File.ReadAllText(SkinFilePath("Light"))

        For Each name In New String() {"PlaceholderTextColor", "PlaceholderFontWeight", "PlaceholderFontStyle"}
            Dim reduced = Regex.Replace(text, "\s+" & name & "=""[^""]*""", String.Empty)
            Assert.AreNotEqual(text, reduced)
            text = reduced
        Next

        Dim ignored As IList(Of String) = Nothing

        Dim skin = LoadSkin(text, ignored)

        Assert.AreEqual(CType(ColorConverter.ConvertFromString("#FF6E7781"), Color), skin.PlaceholderTextColor)
        Assert.AreEqual(System.Windows.FontStyles.Italic, skin.PlaceholderFontStyle)
        Assert.AreEqual(0, ignored.Count)
    End Sub


    <TestMethod>
    Public Sub SkinSave_GraphicsFrameColor_NotWritten()
        Dim bytes As Byte()
        Dim saved As New SkinConfiguration()

        Using strm As New MemoryStream()
            saved.Save(strm)
            bytes = strm.ToArray()
        End Using

        Dim xml = Encoding.UTF8.GetString(bytes)
        Assert.IsFalse(xml.Contains("GraphicsFrameColor"))
        StringAssert.Contains(xml, "TimelineColor=""#FF6FA3FF""")
        StringAssert.Contains(xml, "MarkButtonColor=")
    End Sub


    <TestMethod>
    Public Sub SkinSave_SaveAndLoad_Kept()
        Dim saved As New SkinConfiguration() With {.TimelineColor = Color.FromRgb(1, 2, 3), .SwitchColor = Color.FromRgb(4, 5, 6)}
        Dim bytes As Byte()

        Using strm As New MemoryStream()
            saved.Save(strm)
            bytes = strm.ToArray()
        End Using

        Dim ignored As IList(Of String) = Nothing

        Dim skin = LoadSkin(Encoding.UTF8.GetString(bytes), ignored)

        Assert.AreEqual(Color.FromRgb(1, 2, 3), skin.TimelineColor)
        Assert.AreEqual(Color.FromRgb(4, 5, 6), skin.SwitchColor)
        Assert.AreEqual(0, ignored.Count)
    End Sub


    <TestMethod>
    <DataRow("DarkSkin")>
    <DataRow("Rainbow")>
    <DataRow("Black and white")>
    Public Sub SkinLoad_ShippedSkin_SplitColoursAsLinked(skinName As String)
        Dim text = File.ReadAllText(SkinFilePath(skinName))
        Dim ignored As IList(Of String) = Nothing

        Dim skin = LoadSkin(text, ignored)

        StringAssert.Contains(text, "SecondaryButtonFrameColor=")
        StringAssert.Contains(text, "PlayingTextColor=")
        Assert.AreEqual(skin.ActionButtonFrameColor, skin.SecondaryButtonFrameColor)
        Assert.AreEqual(skin.ActiveTextColor, skin.PlayingTextColor)
    End Sub


    <TestMethod>
    <DataRow("DarkSkin")>
    <DataRow("Rainbow")>
    <DataRow("Black and white")>
    <DataRow("Light")>
    Public Sub SkinFile_ShippedSkin_EverySavedSettingPresent(skinName As String)
        Dim fileNames = AttributeNames(File.ReadAllText(SkinFilePath(skinName)))

        For Each name In AttributeNames(SaveToText(New SkinConfiguration()))
            CollectionAssert.Contains(fileNames, name, name)
        Next
    End Sub


    <TestMethod>
    Public Sub NewSkin_EverySetting_EqualsDarkSkin()
        Dim ignored As IList(Of String) = Nothing
        Dim dark = LoadSkin(File.ReadAllText(SkinFilePath("DarkSkin")), ignored)
        Dim fresh As New SkinConfiguration()

        Assert.AreEqual(0, ignored.Count)

        For Each pi In GetType(SkinConfiguration).GetProperties().Where(Function(p) p.CanWrite AndAlso p.GetIndexParameters().Length = 0)
            Assert.AreEqual(pi.GetValue(dark), pi.GetValue(fresh), pi.Name)
        Next
    End Sub


    <TestMethod>
    Public Sub DefaultSkin_Embedded_EqualsDarkSkinFile()
        Using strm = DefaultSkin.Open()
            Assert.IsNotNull(strm)

            Using reader As New StreamReader(strm)
                Dim text = reader.ReadToEnd()

                Assert.AreEqual(File.ReadAllText(SkinFilePath("DarkSkin")), text)
            End Using
        End Using
    End Sub


    <TestMethod>
    Public Sub DefaultSkin_Loaded_EverySettingEqualsNewSkin()
        Dim skin As New SkinConfiguration()
        skin.MainFontSize = 20
        skin.GraphicsFrameColor = Color.FromRgb(1, 2, 3)
        Dim expected As New SkinConfiguration()
        Dim ignored As IList(Of String)

        Using strm = DefaultSkin.Open()
            ignored = skin.Load(strm)
        End Using

        Assert.AreEqual(0, ignored.Count)
        Assert.IsFalse(skin.HasUnsavedChanges)

        Dim properties = GetType(SkinConfiguration).GetProperties().Where(Function(p) p.CanWrite AndAlso p.GetIndexParameters().Length = 0).ToList()
        Assert.AreEqual(66, properties.Count)

        For Each pi In properties
            Assert.AreEqual(pi.GetValue(expected), pi.GetValue(skin), pi.Name)
        Next
    End Sub


    <TestMethod>
    <DataRow("Rainbow")>
    <DataRow("Black and white")>
    <DataRow("Light")>
    Public Sub LoadDefault_AfterOtherSkin_EverySettingEqualsDarkSkin(skinName As String)
        Dim ignored As IList(Of String) = Nothing
        Dim dark = LoadSkin(File.ReadAllText(SkinFilePath("DarkSkin")), ignored)
        Dim skin = LoadSkin(File.ReadAllText(SkinFilePath(skinName)), ignored)
        skin.MainFontSize = 20
        skin.GraphicsFrameColor = Color.FromRgb(1, 2, 3)

        skin.LoadDefault()

        Dim properties = GetType(SkinConfiguration).GetProperties().Where(Function(p) p.CanWrite AndAlso p.GetIndexParameters().Length = 0).ToList()
        Assert.AreEqual(66, properties.Count)

        For Each pi In properties
            Assert.AreEqual(pi.GetValue(dark), pi.GetValue(skin), pi.Name)
        Next
    End Sub


    <TestMethod>
    Public Sub LoadDefault_AfterChange_NoUnsavedChanges()
        Dim skin As New SkinConfiguration()
        skin.PlayFromMarkColor = Color.FromRgb(1, 2, 3)

        skin.LoadDefault()

        Assert.IsFalse(skin.HasUnsavedChanges)
        Assert.AreEqual(DefaultMarkColor, skin.PlayFromMarkColor)
    End Sub


    <TestMethod>
    Public Sub LoadDefault_ChangedSetting_Raised()
        Dim skin As New SkinConfiguration()
        skin.FrameColor = Color.FromRgb(1, 2, 3)
        Dim raised As New List(Of String)()
        AddHandler skin.PropertyChanged, Sub(sender, args) raised.Add(args.PropertyName)

        skin.LoadDefault()

        CollectionAssert.AreEquivalent(New String() {NameOf(SkinConfiguration.FrameColor), NameOf(SkinConfiguration.HasUnsavedChanges)}, raised)
    End Sub


    <TestMethod>
    Public Sub SkinLoad_OldFile_SplitColoursFromLinked()
        Dim text = File.ReadAllText(SkinFilePath("Rainbow"))

        For Each name In New String() {"SecondaryButtonFrameColor", "PlayingTextColor"}
            Dim reduced = Regex.Replace(text, "\s+" & name & "=""[^""]*""", String.Empty)
            Assert.AreNotEqual(text, reduced)
            text = reduced
        Next

        text = Regex.Replace(text, "ActiveTextColor=""[^""]*""", "ActiveTextColor=""#FF010203""")
        Dim ignored As IList(Of String) = Nothing

        Dim skin = LoadSkin(text, ignored)

        Assert.AreEqual(0, ignored.Count)
        Assert.AreEqual(CType(ColorConverter.ConvertFromString("#FFFCFCFC"), Color), skin.SecondaryButtonFrameColor)
        Assert.AreEqual(Color.FromRgb(1, 2, 3), skin.PlayingTextColor)
    End Sub


    <TestMethod>
    Public Sub SkinSave_SplitColours_Kept()
        Dim saved As New SkinConfiguration() With {
            .SecondaryButtonFrameColor = Color.FromRgb(1, 2, 3),
            .PlayingTextColor = Color.FromRgb(4, 5, 6)}
        Dim bytes As Byte()

        Using strm As New MemoryStream()
            saved.Save(strm)
            bytes = strm.ToArray()
        End Using

        Dim ignored As IList(Of String) = Nothing

        Dim skin = LoadSkin(Encoding.UTF8.GetString(bytes), ignored)

        Assert.AreEqual(0, ignored.Count)
        Assert.AreEqual(Color.FromRgb(1, 2, 3), skin.SecondaryButtonFrameColor)
        Assert.AreEqual(Color.FromRgb(4, 5, 6), skin.PlayingTextColor)
        Assert.AreEqual(saved.ActionButtonFrameColor, skin.ActionButtonFrameColor)
        Assert.AreEqual(saved.ActiveTextColor, skin.ActiveTextColor)
    End Sub


    <TestMethod>
    Public Sub HasUnsavedChanges_New_False()
        Dim skin As New SkinConfiguration()

        Assert.IsFalse(skin.HasUnsavedChanges)
    End Sub


    <TestMethod>
    Public Sub HasUnsavedChanges_Change_True()
        Dim skin As New SkinConfiguration()

        skin.PlayFromMarkColor = Color.FromRgb(1, 2, 3)

        Assert.IsTrue(skin.HasUnsavedChanges)
    End Sub


    <TestMethod>
    Public Sub HasUnsavedChanges_SameValue_False()
        Dim skin As New SkinConfiguration()

        skin.PlayFromMarkColor = skin.PlayFromMarkColor

        Assert.IsFalse(skin.HasUnsavedChanges)
    End Sub


    <TestMethod>
    Public Sub HasUnsavedChanges_AfterLoad_False()
        Dim ignored As IList(Of String) = Nothing

        Dim skin = LoadSkin(File.ReadAllText(SkinFilePath("Rainbow")), ignored)

        Assert.IsFalse(skin.HasUnsavedChanges)
    End Sub


    <TestMethod>
    Public Sub HasUnsavedChanges_ChangeAfterLoad_True()
        Dim ignored As IList(Of String) = Nothing
        Dim skin = LoadSkin(File.ReadAllText(SkinFilePath("Rainbow")), ignored)

        skin.MainTextColor = Color.FromRgb(1, 2, 3)

        Assert.IsTrue(skin.HasUnsavedChanges)
    End Sub


    <TestMethod>
    Public Sub HasUnsavedChanges_LoadAfterChange_False()
        Dim skin As New SkinConfiguration()
        skin.PlayFromMarkColor = Color.FromRgb(1, 2, 3)

        Using strm As New MemoryStream(Encoding.UTF8.GetBytes(File.ReadAllText(SkinFilePath("DarkSkin"))))
            skin.Load(strm)
        End Using

        Assert.IsFalse(skin.HasUnsavedChanges)
    End Sub


    <TestMethod>
    Public Sub HasUnsavedChanges_AfterSave_False()
        Dim skin As New SkinConfiguration()
        skin.PlayFromMarkColor = Color.FromRgb(1, 2, 3)

        Using strm As New MemoryStream()
            skin.Save(strm)
        End Using

        Assert.IsFalse(skin.HasUnsavedChanges)
    End Sub


    <TestMethod>
    Public Sub SkinSave_HasUnsavedChanges_NotWritten()
        Dim skin As New SkinConfiguration()
        skin.PlayFromMarkColor = Color.FromRgb(1, 2, 3)
        Dim bytes As Byte()

        Using strm As New MemoryStream()
            skin.Save(strm)
            bytes = strm.ToArray()
        End Using

        Dim xml = Encoding.UTF8.GetString(bytes)

        Assert.IsFalse(xml.Contains("HasUnsavedChanges"))
    End Sub


    <TestMethod>
    Public Sub HasUnsavedChanges_Changes_RaisedOnceTrueOnceFalse()
        Dim skin As New SkinConfiguration()
        Dim states As New List(Of Boolean)()
        AddHandler skin.PropertyChanged,
            Sub(sender, args)
                If args.PropertyName = NameOf(SkinConfiguration.HasUnsavedChanges) Then
                    states.Add(skin.HasUnsavedChanges)
                End If
            End Sub

        skin.FrameColor = Color.FromRgb(1, 2, 3)
        skin.MainTextColor = Color.FromRgb(4, 5, 6)

        Using strm As New MemoryStream()
            skin.Save(strm)
        End Using

        CollectionAssert.AreEqual(New Boolean() {True, False}, states)
    End Sub

#End Region


#Region " Utility "

    ' Reads a skin as SkinConfiguration.Load does, without its message box on failure.
    Private Shared Function ParseSkin(text As String) As SkinConfiguration
        Return CType(XamlReader.Parse(text), SkinConfiguration)
    End Function


    ' Reads a skin with SkinConfiguration.Load.
    Private Shared Function LoadSkin(text As String, ByRef ignored As IList(Of String)) As SkinConfiguration
        Dim skin As New SkinConfiguration()

        Using strm As New MemoryStream(Encoding.UTF8.GetBytes(text))
            ignored = skin.Load(strm)
        End Using

        Return skin
    End Function


    ' A skin as Save writes it.
    Private Shared Function SaveToText(skin As SkinConfiguration) As String
        Using strm As New MemoryStream()
            skin.Save(strm)
            Return Encoding.UTF8.GetString(strm.ToArray())
        End Using
    End Function


    ' The settings of a skin file: the attributes of its root, without the namespace declarations.
    Private Shared Function AttributeNames(text As String) As List(Of String)
        Return XDocument.Parse(text).Root.Attributes().
            Where(Function(a) Not a.IsNamespaceDeclaration).
            Select(Function(a) a.Name.LocalName).
            ToList()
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
