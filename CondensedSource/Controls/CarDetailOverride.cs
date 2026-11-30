using System.ComponentModel;
using System.Text;

namespace ForzavistaFreeRoam;

internal readonly record struct CarDetailBinding(ulong Manager, ulong LodHead, ulong LodNode, ulong DrawHead, ulong DrawNode)
{
    internal ulong MaskAddress => Manager + 0xB9;
    internal ulong LodAddress => LodNode + 0x40;
    internal ulong DrawAddress => DrawNode + 0x40;
}

internal readonly record struct CarDetailValues(ulong Lod, byte Draw, byte Bits);

// This is the native Override scenario, whose getters take priority over the
// normal render preset. It is independent of scene and vehicle presentation.
internal sealed class CarDetailOverrideMemory(RenderModeIdentity identity,
    Func<ulong, int, byte[]> read, Action<ulong, byte[]>? write, CarDetailBuildMapping mapping)
{
    internal const byte DetailBits = 5; // CarFocusLODMinMax (8), CarDrawAutovista (10)
    private ulong Module => identity.Module;

    internal static bool Supports(GameBuildProfile profile) =>
        CarDetailBuildMapping.ForProfile(profile) is not null;

    internal CarDetailBinding Bind()
    {
        var manager = Pointer(Q(Module + mapping.ManagerGlobalRva));
        var scenario = manager + 0x88;
        Require(Q(scenario) == Module + mapping.ScenarioVtableRva && InlineName(scenario + 0x10, "Override"),
            "Render override scenario changed.");
        var lod = FindDefault(scenario + 0x440, mapping.LodVtableRva, "CarFocusLODMinMax", 8);
        var draw = FindDefault(scenario + 0x540, mapping.DrawVtableRva, "CarDrawAutovista", 10);
        Require(Q(Module + mapping.ManagerGlobalRva) == manager, "Render override manager changed while reading.");
        return new(manager, lod.Head, lod.Node, draw.Head, draw.Node);
    }

    internal void VerifyNativeReaders()
    {
        Require(Q(Module + mapping.LodDescriptorOffsetRva) == 0x440 &&
            Q(Module + mapping.DrawDescriptorOffsetRva) == 0x540 &&
            mapping.NativeReaders.All(reader => Code(reader.Rva, reader.Bytes)),
            "Native car detail readers changed.");
    }

    internal CarDetailValues Read(CarDetailBinding binding)
    {
        Require(Bind() == binding, "The tracked render override is no longer bound.");
        return new(Q(binding.LodAddress), read(binding.DrawAddress, 1)[0],
            (byte)(read(binding.MaskAddress, 1)[0] & DetailBits));
    }

    internal void SetLod(CarDetailBinding binding, ulong expected, ulong desired)
    {
        Require(Bind() == binding && Q(binding.LodAddress) == expected, "LOD value changed before writing.");
        Store(binding.LodAddress, BitConverter.GetBytes(desired));
    }

    internal void SetDraw(CarDetailBinding binding, byte expected, byte desired)
    {
        Require(Bind() == binding && read(binding.DrawAddress, 1)[0] == expected, "Draw value changed before writing.");
        Store(binding.DrawAddress, [desired]);
    }

    internal void SetBits(CarDetailBinding binding, byte expected, byte desired)
    {
        Require(Bind() == binding && (desired & ~DetailBits) == 0, "Render override binding changed.");
        var value = read(binding.MaskAddress, 1)[0];
        Require((value & DetailBits) == expected, "Car detail enable bits changed before writing.");
        Store(binding.MaskAddress, [(byte)((value & ~DetailBits) | desired)]);
    }

    // The native wrapper delegates IsInCockpit to virtual slot 0x258.
    // Qualify its constant-false getter for every exterior camera subtype.
    // Camera transitions and unverified getters suspend the override.
    internal bool IsExteriorCamera()
    {
        try
        {
            var controller = Pointer(identity.Controller);
            if (Q(controller) != Module + mapping.ControllerVtableRva) return false;
            var begin = Pointer(Q(controller + 0xE0));
            if (Q(controller + 0xE8) != begin + 8) return false;
            var holder = Pointer(Q(begin));
            if (Q(holder) != Module + mapping.HolderVtableRva ||
                Q(Module + mapping.HolderVtableRva + 0x40) != Module + mapping.HolderGetterRva ||
                !Code(mapping.HolderGetterRva, "488B8150010000C3")) return false;
            var camera = Pointer(Q(holder + 0x150));
            if (Q(camera) != Module + mapping.CameraVtableRva ||
                Q(Module + mapping.CameraVtableRva + 0x258) != Module + mapping.CameraGetterRva ||
                !Code(mapping.CameraGetterRva, "488B89C8050000488B0148FFA058020000")) return false;
            var child = Pointer(Q(camera + 0x5C8));
            var childVtable = Q(child);
            if (childVtable < Module || childVtable - Module > mapping.SizeOfImage - 0x260UL ||
                (childVtable & 7) != 0) return false;
            return Q(childVtable + 0x258) == Module + mapping.ExteriorCameraGetterRva &&
                Code(mapping.ExteriorCameraGetterRva, "32C0C3") &&
                Q(child) == childVtable && Q(camera + 0x5C8) == child && Q(holder + 0x150) == camera &&
                Q(controller + 0xE0) == begin && Q(begin) == holder;
        }
        catch (Exception error) when (error is InvalidOperationException or Win32Exception) { return false; }
    }

    private (ulong Head, ulong Node) FindDefault(ulong descriptor, ulong vtableRva, string name, byte id)
    {
        var vtable = Module + vtableRva;
        Require(Q(descriptor) == vtable, "Render setting type changed.");
        var getter = Q(vtable + 0x10);
        var bytes = read(getter, 8);
        Require(bytes.AsSpan(0, 3).SequenceEqual(new byte[] { 0x48, 0x8D, 0x05 }) && bytes[7] == 0xC3,
            "Render setting name reader changed.");
        var nameAddress = (ulong)((long)getter + 7 + BitConverter.ToInt32(bytes, 3));
        Require(read(nameAddress, name.Length + 1).SequenceEqual(Encoding.ASCII.GetBytes(name + "\0")) &&
            read(Q(vtable), 6).SequenceEqual(new byte[] { 0xB8, id, 0, 0, 0, 0xC3 }), "Render setting identity changed.");
        var head = Pointer(Q(descriptor + 8));
        Require(Q(descriptor + 0x10) == 1 && read(head + 0x19, 1)[0] == 1 &&
            InlineName(descriptor + 0x38, "Default"), "Render override quality map changed.");
        var node = Pointer(Q(head + 8));
        Require(node != head && Q(node) == head && Q(node + 0x10) == head && read(node + 0x19, 1)[0] == 0 &&
            InlineName(node + 0x20, "Default"), "Render override default entry changed.");
        return (head, node);
    }

    private bool InlineName(ulong address, string name)
    {
        var bytes = read(address, 32);
        return BitConverter.ToUInt64(bytes, 16) == (ulong)name.Length && BitConverter.ToUInt64(bytes, 24) == 15 &&
            bytes.AsSpan(0, name.Length + 1).SequenceEqual(Encoding.ASCII.GetBytes(name + "\0"));
    }

    private bool Code(ulong rva, string signature)
    {
        var expected = Convert.FromHexString(signature);
        return read(Module + rva, expected.Length).SequenceEqual(expected);
    }

    private ulong Q(ulong address) => BitConverter.ToUInt64(read(address, 8));
    private static ulong Pointer(ulong address)
    {
        Require(address is >= 0x10000 and < 0x800000000000 && (address & 7) == 0, "Render pointer is invalid.");
        return address;
    }

    private void Store(ulong address, byte[] value)
    {
        Require(write is not null, "Render settings were opened read-only.");
        write!(address, value);
        Require(read(address, value.Length).SequenceEqual(value), "Render override write did not verify.");
    }

    private static void Require(bool valid, string message)
    {
        if (!valid) throw new InvalidOperationException(message);
    }
}

internal sealed class CarDetailOverrideLease(RenderModeIdentity identity, CarDetailBinding binding, CarDetailValues original)
{
    private bool _lodAttempted, _drawAttempted;
    private byte _bits;
    private byte? _attemptedBits;
    internal bool Applied => _bits == CarDetailOverrideMemory.DetailBits;
    internal bool CleanupPending { get; set; }

    internal bool SameProcess(RenderModeIdentity current) =>
        current.ProcessId == identity.ProcessId && current.StartTicks == identity.StartTicks && current.Module == identity.Module;

    internal bool Update(CarDetailOverrideMemory memory, bool apply)
    {
        var values = memory.Read(binding);
        if (values.Bits != _bits || values.Lod != (_lodAttempted ? 0UL : original.Lod) ||
            values.Draw != (_drawAttempted ? 1 : original.Draw))
            throw new InvalidOperationException("The car detail override changed outside Forzavista.");

        if (apply && !_lodAttempted)
        {
            _lodAttempted = true;
            memory.SetLod(binding, original.Lod, 0);
            _drawAttempted = true;
            memory.SetDraw(binding, original.Draw, 1);
        }

        var desired = apply ? CarDetailOverrideMemory.DetailBits : (byte)0;
        if (_bits == desired) return false;
        _attemptedBits = desired;
        memory.SetBits(binding, _bits, desired);
        _bits = desired;
        _attemptedBits = null;
        return true;
    }

    internal void Restore(CarDetailOverrideMemory memory)
    {
        var values = memory.Read(binding);
        if ((values.Bits != _bits && values.Bits != _attemptedBits && values.Bits != 0) ||
            (values.Lod != original.Lod && !(_lodAttempted && values.Lod == 0)) ||
            (values.Draw != original.Draw && !(_drawAttempted && values.Draw == 1)))
            throw new InvalidOperationException("Car detail restoration cannot verify the owned values.");

        if (values.Bits != 0)
        {
            _attemptedBits = 0;
            memory.SetBits(binding, values.Bits, 0);
        }
        _bits = 0;
        _attemptedBits = null;
        if (values.Draw != original.Draw) memory.SetDraw(binding, values.Draw, original.Draw);
        if (values.Lod != original.Lod) memory.SetLod(binding, values.Lod, original.Lod);
        if (memory.Read(binding) != original)
            throw new InvalidOperationException("Original car detail settings did not verify after restoration.");
    }
}
