using System;
using System.Runtime.InteropServices;

#pragma warning disable CS0660
#pragma warning disable CS0661

namespace WJ
{

    [Serializable]
    [StructLayout(LayoutKind.Explicit)]
    public struct EntityTypeID : IEquatable<EntityTypeID>
    {

        [FieldOffset(8)]
        public EntityType entityType;

        [FieldOffset(0)]
        public TypeID typeID;

        public EntityTypeID(decimal value)
        {
            this = default;
        }

        public EntityTypeID(EntityType entityType, TypeID typeID)
        {
            this = default;
            this.entityType = entityType;
            this.typeID = typeID;
        }

        bool IEquatable<EntityTypeID>.Equals(EntityTypeID other)
        {
            return entityType == other.entityType && typeID == other.typeID;
        }

        public string GetString()
        {
            return $"{entityType}-{typeID.GetString()}";
        }

        public override string ToString()
        {
            return GetString();
        }
    }
}