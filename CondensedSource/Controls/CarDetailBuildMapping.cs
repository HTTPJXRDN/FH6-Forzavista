namespace ForzavistaFreeRoam;

internal sealed record CarDetailBuildMapping
{
    internal required string BuildName { get; init; }
    internal required uint PeTimestamp { get; init; }
    internal required uint SizeOfImage { get; init; }
    internal string? Sha256 { get; init; }
    internal required ulong ManagerGlobalRva { get; init; }
    internal required ulong ScenarioVtableRva { get; init; }
    internal required ulong LodVtableRva { get; init; }
    internal required ulong DrawVtableRva { get; init; }
    internal required ulong LodDescriptorOffsetRva { get; init; }
    internal required ulong DrawDescriptorOffsetRva { get; init; }
    internal required (ulong Rva, string Bytes)[] NativeReaders { get; init; }
    internal required ulong ControllerVtableRva { get; init; }
    internal required ulong HolderVtableRva { get; init; }
    internal required ulong HolderGetterRva { get; init; }
    internal required ulong CameraVtableRva { get; init; }
    internal required ulong CameraGetterRva { get; init; }
    internal required ulong ExteriorCameraGetterRva { get; init; }

    internal static CarDetailBuildMapping Steam479 { get; } = new()
    {
        BuildName = "Steam 6.479.874.0", PeTimestamp = 0x6AE1301C, SizeOfImage = 0xB3EE000,
        Sha256 = "28FE0814168D474F162592D5568479554882D82C6CA6575965B25BBBDFFA89F0",
        ManagerGlobalRva = 0xA857770, ScenarioVtableRva = 0x65B5330,
        LodVtableRva = 0x65B1268, DrawVtableRva = 0x65B1668,
        LodDescriptorOffsetRva = 0x8F3B5A0, DrawDescriptorOffsetRva = 0x8F3B5B0,
        NativeReaders =
        [
            (0x2A74A0C, "48891D5D2DDE07488D4D6FE8542F860033D2488B0D4B2DDE07E806B859FE488B0D3F2DDE07E85A9E59FE"),
            (0x499E2DF, "498D8E88000000F74130000100007416488BD6E879CBFFFF90"),
            (0x499AE84, "488B0515075A04488BDA488D542420488D2C08488D34084C8D4538488D4E08E8081AA8FB488B7C2430807F190075344C8D4720488D5538488D4E08E8FC22A8FB84C0751F488B4740488B6C2458488B742460488903"),
            (0x8E1EAC, "F786B8000000000400007428488B05F1966508488D90C00000004803D6488D88900000004803CEE8F81602000FB618")
        ],
        ControllerVtableRva = 0x64CEE40, HolderVtableRva = 0x64E9F50, HolderGetterRva = 0x56BCB0,
        CameraVtableRva = 0x64FD220, CameraGetterRva = 0x2A4C0E0,
        ExteriorCameraGetterRva = 0x431790
    };

    internal static CarDetailBuildMapping Steam483 { get; } = new()
    {
        BuildName = "Steam 6.483.970.0", PeTimestamp = 0x6AEA6132, SizeOfImage = 0xB3FD000,
        Sha256 = "63791D0B686186C23ADE10A1AE02EFD785045BD818CC89816F472CAD9A69FCB9",
        ScenarioVtableRva = 0x6A819B8,
        ControllerVtableRva = 0x6805868,
        HolderVtableRva = 0x681D870,
        CameraVtableRva = 0x682FAC8,
        LodVtableRva = 0x6918100,
        DrawVtableRva = 0x6A80598,
        ManagerGlobalRva = 0xAA6D6F0,
        LodDescriptorOffsetRva = 0x8F43600,
        DrawDescriptorOffsetRva = 0x8F43610,
        HolderGetterRva = 0xF57930,
        CameraGetterRva = 0x29322B0,
        ExteriorCameraGetterRva = 0x4365B0,
        NativeReaders = [
            (0x295DF9C, "48891D4DF71008488D4D6FE834410A0033D2488B0D3BF71008E856D9BB00488B0D2FF71008E8AABFBB00"),
            (0x16E0D8F, "498D8E88000000F74130000100007416488BD6E899BBFFFF90"),
            (0x16DC954, "488B05A56C8607488BDA488D542420488D2C08488D34084C8D4538488D4E08E838FFD3FE488B7C2430807F190075344C8D4720488D5538488D4E08E82C08D4FE84C0751F488B4740488B6C2458488B742460488903"),
            (0x9CF07C, "488D8E88000000F7413000040000740DE81FE8FFFF0FB6D8E945040000"),
            (0x9CD8B0, "48895C24084889742410574883EC40488B054A5D5708488D542420488D3408488D3C084C8D4638488D4F08E8D0EFA4FF488B5C2430807B190075294C8D4320488D5638488D4F08E8C4F8A4FF84C075140FB64340"),
        ]
    };

    internal static CarDetailBuildMapping Xbox483 { get; } = new()
    {
        BuildName = "Microsoft Store 3.483.970.0", PeTimestamp = 0x6AEA60EB, SizeOfImage = 0xB3E7000,
        ScenarioVtableRva = 0x6A6ED88,
        ControllerVtableRva = 0x67F2698,
        HolderVtableRva = 0x680A6B0,
        CameraVtableRva = 0x681C948,
        LodVtableRva = 0x6905138,
        DrawVtableRva = 0x6A6D968,
        ManagerGlobalRva = 0xAA63F20,
        LodDescriptorOffsetRva = 0x8F3C600,
        DrawDescriptorOffsetRva = 0x8F3C610,
        HolderGetterRva = 0xEDCE20,
        CameraGetterRva = 0x28C5AE0,
        ExteriorCameraGetterRva = 0x3BA760,
        NativeReaders = [
            (0x28F195C, "48891DBD251708488D4D6FE864410A0033D2488B0DAB251708E87625BC00488B0D9F251708E8CA0BBC00"),
            (0x166613F, "498D8E88000000F74130000100007416488BD6E899BBFFFF90"),
            (0x1661D04, "488B05F5A88D07488BDA488D542420488D2C08488D34084C8D4538488D4E08E83874EDFE488B7C2430807F190075344C8D4720488D5538488D4E08E80C4AEEFE84C0751F488B4740488B6C2458488B742460488903"),
            (0x954E4C, "488D8E88000000F7413000040000740DE81FE8FFFF0FB6D8E945040000"),
            (0x953680, "48895C24084889742410574883EC40488B057A8F5E08488D542420488D3408488D3C084C8D4638488D4F08E8B05ABEFF488B5C2430807B190075294C8D4320488D5638488D4F08E88430BFFF84C075140FB64340"),
        ]
    };

    internal static CarDetailBuildMapping Steam498 { get; } = new()
    {
        BuildName = "Steam 6.498.592.0", PeTimestamp = 0x6B05E3C7, SizeOfImage = 0xB418000,
        Sha256 = "4D20B8B9FD162C59DFFCB55E0525C2EE09E4483DD67240AB65B873BD5B7ED3FA",
        ScenarioVtableRva = 0x65CB930,
        ControllerVtableRva = 0x64E5280,
        HolderVtableRva = 0x6500358,
        CameraVtableRva = 0x6513620,
        LodVtableRva = 0x65C7868,
        DrawVtableRva = 0x65C7C68,
        ManagerGlobalRva = 0xA87F800,
        LodDescriptorOffsetRva = 0x8F5C5E0,
        DrawDescriptorOffsetRva = 0x8F5C5F0,
        HolderGetterRva = 0x56CC10,
        CameraGetterRva = 0x2A578C0,
        ExteriorCameraGetterRva = 0x432760,
        NativeReaders = [
            (0x2A801EC, "48891D0DF6DF07488D4D6FE8145B860033D2488B0DFBF5DF07E8163059FE488B0DEFF5DF07E86A1659FE"),
            (0x49AD6DF, "498D8E88000000F74130000100007416488BD6E879CBFFFF90"),
            (0x49AA284, "488B0555235B04488BDA488D542420488D2C08488D34084C8D4538488D4E08E8F836A7FB488B7C2430807F190075344C8D4720488D5538488D4E08E8EC3FA7FB84C0751F488B4740488B6C2458488B742460488903"),
            (0x8E48DC, "F786B8000000000400007428488B05017D6708488D90C00000004803D6488D88900000004803CEE8F81602000FB618"),
        ]
    };

    internal static CarDetailBuildMapping Xbox498 { get; } = new()
    {
        BuildName = "Microsoft Store 3.498.592.0", PeTimestamp = 0x6B05E3B4, SizeOfImage = 0xB405000,
        ScenarioVtableRva = 0x65B8AD0,
        ControllerVtableRva = 0x64D21D0,
        HolderVtableRva = 0x64ED298,
        CameraVtableRva = 0x6500560,
        LodVtableRva = 0x65B4A08,
        DrawVtableRva = 0x65B4E08,
        ManagerGlobalRva = 0xA878B60,
        LodDescriptorOffsetRva = 0x8F565D0,
        DrawDescriptorOffsetRva = 0x8F565E0,
        HolderGetterRva = 0x4F19B0,
        CameraGetterRva = 0x29D88C0,
        ExteriorCameraGetterRva = 0x3B6320,
        NativeReaders = [
            (0x2A015AC, "48891DAD75E707488D4D6FE8D450870033D2488B0D9B75E707E8D69259FE488B0D8F75E707E82A7959FE"),
            (0x494243F, "498D8E88000000F74130000100007416488BD6E879CBFFFF90"),
            (0x493EFE4, "488B05E5756104488BDA488D542420488D2C08488D34084C8D4538488D4E08E8A8E1B4FB488B7C2430807F190075344C8D4720488D5538488D4E08E82CBBB5FB84C0751F488B4740488B6C2458488B742460488903"),
            (0x86AFCC, "F786B8000000000400007428488B0501B66E08488D90C00000004803D6488D88900000004803CEE8F81602000FB618"),
        ]
    };

    internal static CarDetailBuildMapping? ForProfile(GameBuildProfile profile) =>
        new[] { Steam479, Steam483, Xbox483, Steam498, Xbox498 }.FirstOrDefault(map => map.BuildName == profile.Name &&
            map.PeTimestamp == profile.PeTimestamp && map.SizeOfImage == profile.SizeOfImage &&
            (map.Sha256 is null || map.Sha256 == profile.Sha256));
}
