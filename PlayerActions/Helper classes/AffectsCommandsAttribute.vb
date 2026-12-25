''' <summary>
''' Set this attribute on PlayerAction properties that enable or disable commands:
''' the playlist reports their change although they are not saved.
''' </summary>
<AttributeUsage(AttributeTargets.Property, Inherited:=True)>
Public NotInheritable Class AffectsCommandsAttribute
    Inherits Attribute

End Class
