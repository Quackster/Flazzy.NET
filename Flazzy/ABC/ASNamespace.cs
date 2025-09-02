using Flazzy.IO;
using System;
using System.Collections.Generic;

namespace Flazzy.ABC
{
    /// <summary>
    /// Represents a namespace in the bytecode.
    /// </summary>
    public class ASNamespace : FlashItem, IEquatable<ASNamespace>, IPoolConstant
    {
        /// <summary>
        /// Gets or sets the index of the string in <see cref="ASConstantPool.Strings"/> representing the namespace name.
        /// </summary>
        public int NameIndex { get; set; }

        /// <summary>
        /// Constant pool that owns this namespace.
        /// </summary>
        public ASConstantPool Pool { get; private set; }

        /// <summary>
        /// Gets the name of the namespace.
        /// </summary>
        public string Name
        {
            get { return Pool.Strings[NameIndex]; }
        }

        /// <summary>
        /// Gets or sets the kind of namespace this entry should be interpreted as by the loader.
        /// </summary>
        public NamespaceKind Kind { get; set; }

        protected override string DebuggerDisplay
        {
            get { return string.Format("{0}: \"{1}\"", Kind, Name); }
        }

        public static bool operator ==(ASNamespace left, ASNamespace right)
        {
            return EqualityComparer<ASNamespace>.Default.Equals(left, right);
        }

        public static bool operator !=(ASNamespace left, ASNamespace right)
        {
            return !(left == right);
        }

        public ASNamespace(ASConstantPool pool)
        {
            if (pool == null) throw new ArgumentNullException("pool");
            Pool = pool;
        }

        public ASNamespace(ASConstantPool pool, FlashReader input)
            : this(pool)
        {
            if (input == null) throw new ArgumentNullException("input");

            Kind = (NamespaceKind)input.ReadByte();
            if (!Enum.IsDefined(typeof(NamespaceKind), Kind))
            {
                // Show numeric value in hex for clarity
                throw new InvalidCastException(
                    string.Format("Invalid namespace kind value: {0} (0x{1:X2}).", Kind, (byte)Kind));
            }
            NameIndex = input.ReadInt30();
        }

        public string GetAS3Modifiers()
        {
            switch (Kind)
            {
                case NamespaceKind.Package:
                    return "public";
                case NamespaceKind.Private:
                    return "private";
                case NamespaceKind.Explicit:
                    return "explicit";
                case NamespaceKind.StaticProtected:
                case NamespaceKind.Protected:
                    return "protected";
                default:
                    return string.Empty;
            }
        }

        public override void WriteTo(FlashWriter output)
        {
            if (output == null) throw new ArgumentNullException("output");

            output.Write((byte)Kind);
            output.WriteInt30(NameIndex);
        }

        public override int GetHashCode()
        {
            // Compatible with netstandard2.0 (no HashCode.Combine).
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + (Name != null ? Name.GetHashCode() : 0);
                hash = hash * 31 + Kind.GetHashCode();
                return hash;
            }
        }

        public bool Equals(ASNamespace other)
        {
            if (ReferenceEquals(null, other)) return false;
            if (ReferenceEquals(this, other)) return true;

            return string.Equals(Name, other.Name) && Kind == other.Kind;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as ASNamespace);
        }
    }
}
