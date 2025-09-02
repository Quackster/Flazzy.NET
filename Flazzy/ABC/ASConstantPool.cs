using Flazzy.IO;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Flazzy.ABC
{
    /// <summary>
    /// Represents a block of array-based entries that reflect the constants used by all the methods.
    /// </summary>
    public class ASConstantPool : FlashItem
    {
        private readonly Dictionary<ASMultiname, int> _multinamesIndicesCache;
        private readonly Dictionary<string, List<ASMultiname>> _multinamesByNameCache;

        private readonly FlashReader _input;

        public ABCFile ABC { get; }

        public List<int> Integers { get; }
        public List<uint> UIntegers { get; }
        public List<double> Doubles { get; }
        public List<string> Strings { get; }
        public List<ASNamespace> Namespaces { get; }
        public List<ASNamespaceSet> NamespaceSets { get; }
        public List<ASMultiname> Multinames { get; }

        public ASConstantPool()
        {
            _multinamesIndicesCache = new Dictionary<ASMultiname, int>();
            _multinamesByNameCache = new Dictionary<string, List<ASMultiname>>();

            Integers = new List<int>();
            UIntegers = new List<uint>();
            Doubles = new List<double>();
            Strings = new List<string>();
            Namespaces = new List<ASNamespace>();
            NamespaceSets = new List<ASNamespaceSet>();
            Multinames = new List<ASMultiname>();
        }
        public ASConstantPool(ABCFile abc)
            : this()
        {
            ABC = abc;
        }
        public ASConstantPool(ABCFile abc, FlashReader input)
            : this(abc)
        {
            _input = input;

            PopulateList(Integers, input.ReadInt30, 0);
            PopulateList<uint>(UIntegers, input.ReadUInt30, 0);
            PopulateList(Doubles, input.ReadDouble, double.NaN);
            PopulateList(Strings, input.ReadString, null);
            PopulateList(Namespaces, ReadNamespace, null);
            PopulateList(NamespaceSets, ReadNamespaceSet, null);
            PopulateList(Multinames, ReadMultiname, null);
        }

        public object GetConstant(ConstantKind type, int index)
        {
            switch (type)
            {
                case ConstantKind.True: return true;
                case ConstantKind.False: return false;
                case ConstantKind.Null:
                case ConstantKind.Undefined: return null;
                case ConstantKind.String: return Strings[index];
                case ConstantKind.Double: return Doubles[index];
                case ConstantKind.Integer: return Integers[index];
                case ConstantKind.UInteger: return UIntegers[index];
                case ConstantKind.Namespace: return Namespaces[index];
                default: return null;
            }
        }

        public int AddConstant(object value, bool recycle = true)
        {
            switch (Type.GetTypeCode(value.GetType()))
            {
                case TypeCode.Int32: return AddConstant(Integers, (int)value, recycle);
                case TypeCode.UInt32: return AddConstant(UIntegers, (uint)value, recycle);
                case TypeCode.Double: return AddConstant(Doubles, (double)value, recycle);
                case TypeCode.String: return AddConstant(Strings, (string)value, recycle);
                default:
                    if (value is ASMultiname multiname)
                        return AddConstant(Multinames, multiname, recycle);
                    else if (value is ASNamespace @namespace)
                        return AddConstant(Namespaces, @namespace, recycle);
                    else if (value is ASNamespaceSet namespaceSet)
                        return AddConstant(NamespaceSets, namespaceSet, recycle);
                    else
                        throw new ArgumentException("The provided value does not belong anywhere in the constant pool.", nameof(value));
            }
        }

        protected virtual int AddConstant<T>(List<T> constants, T value, bool recycle)
        {
            int index = -1;
            if (recycle)
            {
                // List<T>.IndexOf(value, 1) is not available in .NET Standard 2.0; do it manually
                for (int i = 1; i < constants.Count; i++)
                {
                    if (object.Equals(constants[i], value))
                    {
                        index = i;
                        break;
                    }
                }
            }
            if (index == -1)
            {
                constants.Add(value);
                index = (constants.Count - 1);
            }
            return index;
        }

        public int GetMultinameIndex(string name)
        {
            var indices = GetMultinameIndices(name);
            using (var enumerator = indices.GetEnumerator())
            {
                return enumerator.MoveNext() ? enumerator.Current : 0;
            }
        }
        public ASMultiname GetMultiname(string name)
        {
            var multinames = GetMultinames(name);
            using (var enumerator = multinames.GetEnumerator())
            {
                return enumerator.MoveNext() ? enumerator.Current : null;
            }
        }

        public IEnumerable<int> GetMultinameIndices(string name)
        {
            foreach (ASMultiname multiname in GetMultinames(name))
            {
                yield return _multinamesIndicesCache[multiname];
            }
        }
        public IEnumerable<ASMultiname> GetMultinames(string name)
        {
            List<ASMultiname> multinames;
            if (_multinamesByNameCache.TryGetValue(name, out multinames))
                return multinames;
            return Enumerable.Empty<ASMultiname>();
        }

        private ASMultiname ReadMultiname()
        {
            ASMultiname multiname = new ASMultiname(this, _input);
            if (!string.IsNullOrWhiteSpace(multiname.Name))
            {
                List<ASMultiname> multinames;
                if (!_multinamesByNameCache.TryGetValue(multiname.Name, out multinames))
                {
                    multinames = new List<ASMultiname>();
                    _multinamesByNameCache.Add(multiname.Name, multinames);
                }
                multinames.Add(multiname);
            }
            _multinamesIndicesCache.Add(multiname, Multinames.Count);
            return multiname;
        }
        private ASNamespace ReadNamespace()
        {
            return new ASNamespace(this, _input);
        }
        private ASNamespaceSet ReadNamespaceSet()
        {
            return new ASNamespaceSet(this, _input);
        }

        private void PopulateList<T>(List<T> list, Func<T> reader, T defaultValue)
        {
            int capacity = _input.ReadInt30();
            list.Capacity = capacity;
            if (list.Equals(Multinames))
            {
                // No Dictionary.EnsureCapacity or TrimExcess on .NET Standard 2.0 dictionaries
                // Just skip this for now; lists are pre-sized via Capacity above.
            }
            if (capacity > 0)
            {
                list.Add(defaultValue);
                for (int i = 1; i < capacity; i++)
                {
                    T value = reader();
                    list.Add(value);
                }
            }
        }

        public override void WriteTo(FlashWriter output)
        {
            WriteTo(output, output.WriteInt30, Integers);
            WriteTo(output, output.WriteUInt30, UIntegers);
            WriteTo(output, output.Write, Doubles);
            WriteTo(output, output.Write, Strings);
            WriteTo(output, output.WriteItem, Namespaces);
            WriteTo(output, output.WriteItem, NamespaceSets);
            WriteTo(output, output.WriteItem, Multinames);
        }
        private void WriteTo<T>(FlashWriter output, Action<T> writer, List<T> constants)
        {
            output.WriteInt30(constants.Count);
            for (int i = 1; i < constants.Count; i++)
            {
                T value = constants[i];
                writer(value);
            }
        }
    }
}
