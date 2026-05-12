using System;
using System.Runtime.InteropServices;

namespace WJ {

    // 实体唯一ID，高32位存实体类型，低32位存实体编号
    [StructLayout(LayoutKind.Explicit)]
    public struct UniqueID : IEquatable<UniqueID> {

        public static UniqueID Zero = new UniqueID(0, 0);

        [FieldOffset(0)]
        public ulong value;

        [FieldOffset(0)]
        public int entityType;

        [FieldOffset(4)]
        public int id;

        public UniqueID(int entityType, int entityID) {
            value = 0uL;
            this.entityType = entityType;
            id = entityID;
        }

        public string GetString() {
            return $"{entityType}_{id}";
        }

        bool IEquatable<UniqueID>.Equals(UniqueID other) {
            return value == other.value;
        }

        public override bool Equals(object obj) {
            if (obj is UniqueID other) {
                return value == other.value;
            }
            return false;
        }

        public override int GetHashCode() {
            return value.GetHashCode();
        }

        public static bool operator ==(UniqueID a, UniqueID b) {
            return a.value == b.value;
        }

        public static bool operator !=(UniqueID a, UniqueID b) {
            return a.value != b.value;
        }
    }
}
