using System;
using System.Collections.Generic;
using Flazzy.IO;

namespace Flazzy.ABC
{
    public class ASMultiname : FlashItem, IEquatable<ASMultiname>, IPoolConstant, IQName, IRTQName, IMultiname, IMultinameL
    {
        public MultinameKind Kind { get; set; }

        public ASConstantPool Pool { get; private set; }

        public bool IsRuntime
        {
            get
            {
                switch (Kind)
                {
                    case MultinameKind.RTQName:
                    case MultinameKind.RTQNameA:
                    case MultinameKind.MultinameL:
                    case MultinameKind.MultinameLA:
                        return true;
                    default:
                        return false;
                }
            }
        }

        public bool IsAttribute
        {
            get
            {
                switch (Kind)
                {
                    case MultinameKind.QNameA:
                    case MultinameKind.RTQNameA:
                    case MultinameKind.RTQNameLA:
                    case MultinameKind.MultinameA:
                    case MultinameKind.MultinameLA:
                        return true;
                    default:
                        return false;
                }
            }
        }

        public bool IsNameNeeded
        {
            get
            {
                switch (Kind)
                {
                    case MultinameKind.RTQNameL:
                    case MultinameKind.RTQNameLA:
                    case MultinameKind.MultinameL:
                    case MultinameKind.MultinameLA:
                        return true;
                    default:
                        return false;
                }
            }
        }

        public bool IsNamespaceNeeded
        {
            get
            {
                switch (Kind)
                {
                    case MultinameKind.RTQName:
                    case MultinameKind.RTQNameA:
                    case MultinameKind.RTQNameL:
                    case MultinameKind.RTQNameLA:
                        return true;
                    default:
                        return false;
                }
            }
        }

        public int NameIndex { get; set; }
        public string Name
        {
            get { return Pool.Strings[NameIndex]; }
        }

        public int QNameIndex { get; set; }
        public ASMultiname QName
        {
            get { return Pool.Multinames[QNameIndex]; }
        }

        public int NamespaceIndex { get; set; }
        public ASNamespace Namespace
        {
            get { return Pool.Namespaces[NamespaceIndex]; }
        }

        public int NamespaceSetIndex { get; set; }
        public ASNamespaceSet NamespaceSet
        {
            get { return Pool.NamespaceSets[NamespaceSetIndex]; }
        }

        public List<int> TypeIndices { get; }

        protected override string DebuggerDisplay
        {
            get { return string.Format("{0}: \"{1}.{2}\"", Kind, Namespace.Name, Name); }
        }

        public static bool operator ==(ASMultiname left, ASMultiname right)
        {
            return EqualityComparer<ASMultiname>.Default.Equals(left, right);
        }

        public static bool operator !=(ASMultiname left, ASMultiname right)
        {
            return !(left == right);
        }

        public ASMultiname(ASConstantPool pool)
        {
            if (pool == null) throw new ArgumentNullException("pool");
            Pool = pool;
            TypeIndices = new List<int>();
        }

        public ASMultiname(ASConstantPool pool, FlashReader input)
            : this(pool)
        {
            if (input == null) throw new ArgumentNullException("input");

            Kind = (MultinameKind)input.ReadByte();
            switch (Kind)
            {
                case MultinameKind.QName:
                case MultinameKind.QNameA:
                    {
                        NamespaceIndex = input.ReadInt30();
                        NameIndex = input.ReadInt30();
                        break;
                    }

                case MultinameKind.RTQName:
                case MultinameKind.RTQNameA:
                    {
                        NameIndex = input.ReadInt30();
                        break;
                    }

                case MultinameKind.RTQNameL:
                case MultinameKind.RTQNameLA:
                    {
                        /* No data. */
                        break;
                    }

                case MultinameKind.Multiname:
                case MultinameKind.MultinameA:
                    {
                        NameIndex = input.ReadInt30();
                        NamespaceSetIndex = input.ReadInt30();
                        break;
                    }

                case MultinameKind.MultinameL:
                case MultinameKind.MultinameLA:
                    {
                        NamespaceSetIndex = input.ReadInt30();
                        break;
                    }

                case MultinameKind.TypeName:
                    {
                        QNameIndex = input.ReadInt30();
                        TypeIndices.Capacity = input.ReadInt30();
                        for (int i = 0; i < TypeIndices.Capacity; i++)
                        {
                            int typeIndex = input.ReadInt30();
                            TypeIndices.Add(typeIndex);
                        }
                        break;
                    }
            }
        }

        public IEnumerable<ASMultiname> GetTypes()
        {
            for (int i = 0; i < TypeIndices.Count; i++)
            {
                yield return Pool.Multinames[TypeIndices[i]];
            }
        }

        public override void WriteTo(FlashWriter output)
        {
            if (output == null) throw new ArgumentNullException("output");

            output.Write((byte)Kind);
            switch (Kind)
            {
                case MultinameKind.QName:
                case MultinameKind.QNameA:
                    {
                        output.WriteInt30(NamespaceIndex);
                        output.WriteInt30(NameIndex);
                        break;
                    }

                case MultinameKind.RTQName:
                case MultinameKind.RTQNameA:
                    {
                        output.WriteInt30(NameIndex);
                        break;
                    }

                case MultinameKind.RTQNameL:
                case MultinameKind.RTQNameLA:
                    {
                        /* No data. */
                        break;
                    }

                case MultinameKind.Multiname:
                case MultinameKind.MultinameA:
                    {
                        output.WriteInt30(NameIndex);
                        output.WriteInt30(NamespaceSetIndex);
                        break;
                    }

                case MultinameKind.MultinameL:
                case MultinameKind.MultinameLA:
                    {
                        output.WriteInt30(NamespaceSetIndex);
                        break;
                    }

                case MultinameKind.TypeName:
                    {
                        output.WriteInt30(QNameIndex);
                        output.WriteInt30(TypeIndices.Count);
                        for (int i = 0; i < TypeIndices.Count; i++)
                        {
                            int typeIndex = TypeIndices[i];
                            output.WriteInt30(typeIndex);
                        }
                        break;
                    }
            }
        }

        public override int GetHashCode()
        {
            // Replace HashCode.Combine with a classic, stable algorithm.
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + Kind.GetHashCode();
                hash = hash * 31 + (IsRuntime ? 1 : 0);
                hash = hash * 31 + (IsAttribute ? 1 : 0);
                hash = hash * 31 + (IsNameNeeded ? 1 : 0);
                hash = hash * 31 + (IsNamespaceNeeded ? 1 : 0);
                hash = hash * 31 + (Name != null ? Name.GetHashCode() : 0);
                hash = hash * 31 + (QName != null ? QName.GetHashCode() : 0);
                hash = hash * 31 + (Namespace != null ? Namespace.GetHashCode() : 0);
                hash = hash * 31 + (NamespaceSet != null ? NamespaceSet.GetHashCode() : 0);
                return hash;
            }
        }

        public bool Equals(ASMultiname other)
        {
            if (other == null) return false;
            if (!ReferenceEquals(this, other) && Pool == other.Pool) return false;

            // If pools differ, compare by value.
            if (Pool != other.Pool)
            {
                if (Kind != other.Kind) return false;
                if (IsRuntime != other.IsRuntime) return false;
                if (IsAttribute != other.IsAttribute) return false;
                if (IsNameNeeded != other.IsNameNeeded) return false;
                if (IsNamespaceNeeded != other.IsNamespaceNeeded) return false;
                if (!string.Equals(Name, other.Name)) return false;
                if (!Equals(QName, other.QName)) return false;
                if (!Equals(Namespace, other.Namespace)) return false;
                if (!Equals(NamespaceSet, other.NamespaceSet)) return false;
            }

            return true;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as ASMultiname);
        }
    }
}
