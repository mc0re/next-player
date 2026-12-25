Imports System.Configuration
Imports System.Reflection
Imports NextPlayer


''' <summary>
''' The places where added actions land in the playlist, and the stored default place.
''' </summary>
<TestClass>
<TestCategory("AddPlacement")>
Public Class AddPlacementTest

#Region " Tests "

    <TestMethod>
    <DataRow(AddPlaces.Before, 0, 5, 0)>
    <DataRow(AddPlaces.Before, 2, 5, 2)>
    <DataRow(AddPlaces.Before, 4, 5, 4)>
    <DataRow(AddPlaces.After, 0, 5, 1)>
    <DataRow(AddPlaces.After, 2, 5, 3)>
    <DataRow(AddPlaces.After, 4, 5, 5)>
    <DataRow(AddPlaces.End, 0, 5, 5)>
    <DataRow(AddPlaces.End, 2, 5, 5)>
    <DataRow(AddPlaces.End, 4, 5, 5)>
    <DataRow(AddPlaces.Before, -1, 5, 5)>
    <DataRow(AddPlaces.After, -1, 5, 5)>
    <DataRow(AddPlaces.End, -1, 5, 5)>
    <DataRow(AddPlaces.Before, -1, 0, 0)>
    <DataRow(AddPlaces.After, -1, 0, 0)>
    <DataRow(AddPlaces.End, -1, 0, 0)>
    <DataRow(AddPlaces.Before, 5, 5, 5)>
    Public Sub GetInsertIndex_Place_Ok(place As AddPlaces, selectedIndex As Integer, count As Integer, expected As Integer)
        Assert.AreEqual(expected, AddPlacement.GetInsertIndex(place, selectedIndex, count))
    End Sub


    <TestMethod>
    <DataRow(-1, 0)>
    <DataRow(-1, 3)>
    <DataRow(1, 3)>
    Public Sub CanAdd_NoPlace_True(selectedIndex As Integer, count As Integer)
        Assert.IsTrue(AddPlacement.CanAdd(Nothing, selectedIndex, count))
        Assert.IsTrue(AddPlacement.CanAdd(3, selectedIndex, count))
    End Sub


    <TestMethod>
    <DataRow(AddPlaces.Before, -1, 0, False)>
    <DataRow(AddPlaces.After, -1, 0, False)>
    <DataRow(AddPlaces.End, -1, 0, True)>
    <DataRow(AddPlaces.Before, -1, 3, False)>
    <DataRow(AddPlaces.After, -1, 3, False)>
    <DataRow(AddPlaces.End, -1, 3, True)>
    <DataRow(AddPlaces.Before, 0, 3, True)>
    <DataRow(AddPlaces.After, 2, 3, True)>
    <DataRow(AddPlaces.End, 1, 3, True)>
    Public Sub CanAdd_Place_Ok(place As AddPlaces, selectedIndex As Integer, count As Integer, expected As Boolean)
        Assert.AreEqual(expected, AddPlacement.CanAdd(place, selectedIndex, count))
    End Sub


    <TestMethod>
    <DataRow(AddPlaces.Before)>
    <DataRow(AddPlaces.After)>
    <DataRow(AddPlaces.End)>
    Public Sub Insert_ThreeItemsEmptyList_DialogOrder(place As AddPlaces)
        Dim list As New List(Of String)()

        Dim last = New AddPlacement().Insert(list, {"a", "b", "c"}, place, -1)

        Assert.AreEqual(2, last)
        Assert.AreEqual("a,b,c", String.Join(",", list))
    End Sub


    <TestMethod>
    <DataRow(AddPlaces.Before, 0, "x,y,z,r0,r1,r2,r3", 2)>
    <DataRow(AddPlaces.Before, 2, "r0,r1,x,y,z,r2,r3", 4)>
    <DataRow(AddPlaces.Before, 3, "r0,r1,r2,x,y,z,r3", 5)>
    <DataRow(AddPlaces.After, 0, "r0,x,y,z,r1,r2,r3", 3)>
    <DataRow(AddPlaces.After, 1, "r0,r1,x,y,z,r2,r3", 4)>
    <DataRow(AddPlaces.After, 3, "r0,r1,r2,r3,x,y,z", 6)>
    <DataRow(AddPlaces.End, 0, "r0,r1,r2,r3,x,y,z", 6)>
    <DataRow(AddPlaces.End, -1, "r0,r1,r2,r3,x,y,z", 6)>
    Public Sub Insert_ThreeItems_BlockAtPlace(place As AddPlaces, selectedIndex As Integer, expected As String, expectedLast As Integer)
        Dim list As New List(Of String)({"r0", "r1", "r2", "r3"})

        Dim last = New AddPlacement().Insert(list, {"x", "y", "z"}, place, selectedIndex)

        Assert.AreEqual(expected, String.Join(",", list))
        Assert.AreEqual(expectedLast, last)
    End Sub


    <TestMethod>
    Public Sub Insert_NoPlace_DefaultUsedAndKept()
        Dim placement As New AddPlacement() With {.DefaultPlace = AddPlaces.Before}
        Dim list As New List(Of String)({"r0", "r1", "r2"})

        Dim last = placement.Insert(list, {"x"}, Nothing, 1)

        Assert.AreEqual("r0,x,r1,r2", String.Join(",", list))
        Assert.AreEqual(1, last)
        Assert.AreEqual(AddPlaces.Before, placement.DefaultPlace)
    End Sub


    <TestMethod>
    Public Sub Insert_FreshPlacement_AfterSelection()
        Dim list As New List(Of String)({"r0", "r1", "r2"})

        Dim placement As New AddPlacement()

        placement.Insert(list, {"x"}, Nothing, 1)

        Assert.AreEqual("r0,r1,x,r2", String.Join(",", list))
        Assert.AreEqual(AddPlaces.After, placement.DefaultPlace)
    End Sub


    <TestMethod>
    Public Sub Insert_NamedPlace_StoredAsDefault()
        Dim placement As New AddPlacement() With {.DefaultPlace = AddPlaces.After}
        Dim names = Record(placement)
        Dim list As New List(Of String)({"r0", "r1", "r2"})

        placement.Insert(list, {"x"}, AddPlaces.End, 1)

        Assert.AreEqual("r0,r1,r2,x", String.Join(",", list))
        Assert.AreEqual(AddPlaces.End, placement.DefaultPlace)
        Assert.IsTrue(names.Contains("DefaultPlace"))
        Assert.IsTrue(names.Contains("DefaultIndex"))
    End Sub


    <TestMethod>
    Public Sub Insert_NamedPlaceNothingInserted_DefaultKept()
        Dim placement As New AddPlacement() With {.DefaultPlace = AddPlaces.After}
        Dim names = Record(placement)
        Dim list As New List(Of String)({"r0", "r1"})

        Dim last = placement.Insert(list, New String() {}, AddPlaces.Before, 1)

        Assert.AreEqual(-1, last)
        Assert.AreEqual("r0,r1", String.Join(",", list))
        Assert.AreEqual(AddPlaces.After, placement.DefaultPlace)
        Assert.AreEqual(0, names.Count)
    End Sub


    <TestMethod>
    Public Sub Insert_DefaultBeforeNoSelection_AtEndDefaultKept()
        Dim placement As New AddPlacement() With {.DefaultPlace = AddPlaces.Before}
        Dim list As New List(Of String)({"r0", "r1"})

        placement.Insert(list, {"x"}, Nothing, -1)

        Assert.AreEqual("r0,r1,x", String.Join(",", list))
        Assert.AreEqual(AddPlaces.Before, placement.DefaultPlace)
    End Sub


    <TestMethod>
    Public Sub Insert_NamedEndNoSelection_StoredAsDefault()
        Dim placement As New AddPlacement() With {.DefaultPlace = AddPlaces.After}
        Dim list As New List(Of String)({"r0"})

        placement.Insert(list, {"x"}, AddPlaces.End, -1)

        Assert.AreEqual("r0,x", String.Join(",", list))
        Assert.AreEqual(AddPlaces.End, placement.DefaultPlace)
    End Sub


    <TestMethod>
    Public Sub Update_Selection_IndexesNotified()
        Dim placement As New AddPlacement()
        Dim names = Record(placement)

        placement.Update(1, 3)

        Assert.AreEqual(1, placement.SelectedIndex)
        Assert.AreEqual(3, placement.Count)
        Assert.IsTrue(placement.HasSelection)
        Assert.AreEqual(1, placement.BeforeIndex)
        Assert.AreEqual(2, placement.AfterIndex)
        Assert.AreEqual(3, placement.EndIndex)
        Assert.AreEqual(2, placement.DefaultIndex)
        CollectionAssert.AreEqual(
            New String() {"SelectedIndex", "Count", "HasSelection", "BeforeIndex", "AfterIndex", "EndIndex", "DefaultIndex"},
            names)
    End Sub


    <TestMethod>
    Public Sub Update_SameValues_NoNotification()
        Dim placement As New AddPlacement()
        placement.Update(1, 3)
        Dim names = Record(placement)

        placement.Update(1, 3)

        Assert.AreEqual(0, names.Count)
    End Sub


    <TestMethod>
    Public Sub Update_NoSelection_AllAtEnd()
        Dim placement As New AddPlacement()

        placement.Update(-1, 3)

        Assert.IsFalse(placement.HasSelection)
        Assert.AreEqual(3, placement.BeforeIndex)
        Assert.AreEqual(3, placement.AfterIndex)
        Assert.AreEqual(3, placement.EndIndex)
        Assert.AreEqual(3, placement.DefaultIndex)

        placement.Update(-1, 0)

        Assert.AreEqual(0, placement.BeforeIndex)
        Assert.AreEqual(0, placement.AfterIndex)
        Assert.AreEqual(0, placement.EndIndex)
        Assert.AreEqual(0, placement.DefaultIndex)
    End Sub


    <TestMethod>
    Public Sub GetIndex_NoPlace_DefaultIndex()
        Dim placement As New AddPlacement() With {.DefaultPlace = AddPlaces.Before}
        placement.Update(2, 5)

        Assert.AreEqual(2, placement.GetIndex(Nothing))
        Assert.AreEqual(placement.DefaultIndex, placement.GetIndex(Nothing))

        placement.DefaultPlace = AddPlaces.End

        Assert.AreEqual(5, placement.GetIndex(Nothing))
    End Sub


    <TestMethod>
    <DataRow(AddPlaces.Before, 2)>
    <DataRow(AddPlaces.After, 3)>
    <DataRow(AddPlaces.End, 5)>
    Public Sub GetIndex_Place_PlaceIndex(place As AddPlaces, expected As Integer)
        Dim placement As New AddPlacement() With {.DefaultPlace = AddPlaces.After}
        placement.Update(2, 5)

        Assert.AreEqual(expected, placement.GetIndex(place))
    End Sub


    <TestMethod>
    Public Sub GetIndex_NothingSelected_End()
        Dim placement As New AddPlacement() With {.DefaultPlace = AddPlaces.Before}
        placement.Update(-1, 4)

        Assert.AreEqual(4, placement.GetIndex(AddPlaces.Before))
        Assert.AreEqual(4, placement.GetIndex(Nothing))
    End Sub


    <TestMethod>
    Public Sub DefaultPlace_Changed_DefaultIndexNotified()
        Dim placement As New AddPlacement()
        placement.Update(1, 3)
        Dim names = Record(placement)

        placement.DefaultPlace = AddPlaces.Before

        Assert.AreEqual(1, placement.DefaultIndex)
        CollectionAssert.AreEqual(New String() {"DefaultPlace", "DefaultIndex"}, names)

        placement.DefaultPlace = AddPlaces.Before

        Assert.AreEqual(2, names.Count)
    End Sub


    <TestMethod>
    Public Sub AddPlaceSetting_Default_After()
        Dim pi = GetSettingProperty()

        Assert.IsNotNull(pi.GetCustomAttribute(Of UserScopedSettingAttribute)())
        Assert.AreEqual(GetType(AddPlaces), pi.PropertyType)

        Dim text = pi.GetCustomAttribute(Of DefaultSettingValueAttribute)().Value
        Dim loaded As New SettingsPropertyValue(CreateSettingsProperty()) With {.SerializedValue = text}

        Assert.AreEqual(AddPlaces.After, CType(loaded.PropertyValue, AddPlaces))
    End Sub


    <TestMethod>
    <DataRow(AddPlaces.Before)>
    <DataRow(AddPlaces.After)>
    <DataRow(AddPlaces.End)>
    Public Sub AddPlaceSetting_SaveLoad_Ok(place As AddPlaces)
        Dim prop = CreateSettingsProperty()
        Dim saved As New SettingsPropertyValue(prop) With {.PropertyValue = place}
        Dim loaded As New SettingsPropertyValue(prop) With {.SerializedValue = saved.SerializedValue}

        Assert.AreEqual(place, CType(loaded.PropertyValue, AddPlaces))
        Assert.AreEqual(place.ToString(), saved.SerializedValue)
    End Sub

#End Region


#Region " Utility "

    Private Shared Function Record(placement As AddPlacement) As List(Of String)
        Dim names As New List(Of String)()

        AddHandler placement.PropertyChanged, Sub(sender, args) names.Add(args.PropertyName)

        Return names
    End Function


    Private Shared Function GetSettingProperty() As PropertyInfo
        Return GetType(AppConfiguration).Assembly.GetType("NextPlayer.MySettings").GetProperty("AddPlace")
    End Function


    Private Shared Function CreateSettingsProperty() As SettingsProperty
        Return New SettingsProperty("AddPlace") With {
            .PropertyType = GetType(AddPlaces),
            .SerializeAs = SettingsSerializeAs.String
        }
    End Function

#End Region

End Class
