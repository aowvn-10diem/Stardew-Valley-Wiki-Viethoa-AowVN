using System;
using System.Linq;
using System.Xml.Serialization;

namespace AowVN.MaSave
{
    /// <summary>Thay cho <c>new XmlSerializer(...)</c> trong game: có mã làm sẵn thì dùng, không thì để .NET tự sinh như cũ.</summary>
    public static partial class Kho
    {
        public static XmlSerializer Tao(Type kieu, Type[] kem)
        {
            if (Bang.TryGetValue(kieu, out var co) && co.Kem.Length == kem.Length && co.Kem.All(kem.Contains))
                return co.Tao();
            return kem.Length == 0 ? new XmlSerializer(kieu) : new XmlSerializer(kieu, kem);
        }

        public static XmlSerializer Tao(Type kieu)
        {
            return Tao(kieu, Type.EmptyTypes);
        }
    }
}
