namespace ForzavistaFreeRoam;

// Exact supported executable identities. Xbox fields were mapped independently
// by COL/hierarchy/method shape plus unique normalized code, then read-only
// current-player checks. No relative platform-wide address adjustment is used.
internal sealed record DrlBuildMapping
{
    internal required string BuildName { get; init; }
    internal required uint PeTimestamp { get; init; }
    internal required uint SizeOfImage { get; init; }
    internal required ulong RenderProxyVtableRva { get; init; }
    internal required ulong PlayerRenderModelVtableRva { get; init; }
    internal required ulong CarSceneVtableRva { get; init; }
    internal required ulong SceneControlVtableRva { get; init; }
    internal required ulong PoseVtableRva { get; init; }
    internal required ulong PoseControlVtableRva { get; init; }
    internal required ulong CarRenderModelWrapperVtableRva { get; init; }
    internal required ulong CarModelInstanceVtableRva { get; init; }
    internal required ulong CarModelResourceVtableRva { get; init; }
    internal required ulong MaterialVtableRva { get; init; }
    internal required ulong MaterialControlVtableRva { get; init; }
    internal required ulong ColorParameterVtableRva { get; init; }
    internal required ulong FloatParameterVtableRva { get; init; }
    internal required ulong BoolParameterVtableRva { get; init; }
    internal required ulong VectorParameterVtableRva { get; init; }
    internal required ulong TextureParameterVtableRva { get; init; }
    internal required ulong TriggerParameterVtableRva { get; init; }
    internal required ulong TextureResourceVtableRva { get; init; }
    internal required ulong ConstantBufferVtableRva { get; init; }
    internal required ulong LightEvaluatorRva { get; init; }
    internal required ulong LightVehicleVtableRva { get; init; }
    internal required ulong UploadRva { get; init; }
    internal required ulong WalkRva { get; init; }
    internal required ulong AllocatorGlobalRva { get; init; }
    internal required IReadOnlyList<(long Offset, string Hex)> FadeSignatures { get; init; }

    internal static DrlBuildMapping Steam { get; } = new()
    {
        BuildName = "Steam 6.461.691.0", PeTimestamp = 0x6ABA8552, SizeOfImage = 0xB3C0000,
        RenderProxyVtableRva = 0x6EBD320,
        PlayerRenderModelVtableRva = 0x6FA60C0,
        CarSceneVtableRva = 0x65B4398,
        SceneControlVtableRva = 0x6FA3330,
        PoseVtableRva = 0x6474B18,
        PoseControlVtableRva = 0x6475348,
        CarRenderModelWrapperVtableRva = 0x65C6408,
        CarModelInstanceVtableRva = 0x6474E38,
        CarModelResourceVtableRva = 0x6474CA8,
        MaterialVtableRva = 0x65EB720,
        MaterialControlVtableRva = 0x6475280,
        ColorParameterVtableRva = 0x6578438,
        FloatParameterVtableRva = 0x6578478,
        BoolParameterVtableRva = 0x65784B8,
        VectorParameterVtableRva = 0x65785B8,
        TextureParameterVtableRva = 0x6578638,
        TriggerParameterVtableRva = 0x65786F8,
        TextureResourceVtableRva = 0x6577DD0,
        ConstantBufferVtableRva = 0x65E6788,
        LightEvaluatorRva = 0x2AAA2E0,
        LightVehicleVtableRva = 0x64A3D38,
        UploadRva = 0x14FEC00,
        WalkRva = 0x14FF170,
        AllocatorGlobalRva = 0xA82C398,
        FadeSignatures = [
            (576, "E88BFBFFFF"),
            (-169, "E8D4FAFFFF"),
            (-1488, "48895C2408574883EC208B01488BFAFFC8488BD983F814"),
            (-1436, "4863430848634B048B048289048A"),
            (-1135, "48634308F30F100482F30F59431448634304F30F110482"),
            (-652, "449DAA02"),
            (-620, "719EAA02"),
        ]
    };

    internal static DrlBuildMapping Xbox { get; } = new()
    {
        BuildName = "Microsoft Store 3.461.691.0", PeTimestamp = 0x6ABA856E, SizeOfImage = 0xB3AD000,
        RenderProxyVtableRva = 0x6EAB7F0,
        PlayerRenderModelVtableRva = 0x6F94730,
        CarSceneVtableRva = 0x65A15B0,
        SceneControlVtableRva = 0x6F91930,
        PoseVtableRva = 0x6461A58,
        PoseControlVtableRva = 0x6462288,
        CarRenderModelWrapperVtableRva = 0x65B3608,
        CarModelInstanceVtableRva = 0x6461D78,
        CarModelResourceVtableRva = 0x6461BE8,
        MaterialVtableRva = 0x65D8900,
        MaterialControlVtableRva = 0x64621C0,
        ColorParameterVtableRva = 0x65655F8,
        FloatParameterVtableRva = 0x6565638,
        BoolParameterVtableRva = 0x6565678,
        VectorParameterVtableRva = 0x6565778,
        TextureParameterVtableRva = 0x65657F8,
        TriggerParameterVtableRva = 0x65658B8,
        TextureResourceVtableRva = 0x6564F90,
        ConstantBufferVtableRva = 0x65D3960,
        LightEvaluatorRva = 0x2A2BD70,
        LightVehicleVtableRva = 0x6490C18,
        UploadRva = 0x1487010,
        WalkRva = 0x1487580,
        AllocatorGlobalRva = 0xA8256C0,
        FadeSignatures = [
            (576, "E88BFBFFFF"),
            (-169, "E8D4FAFFFF"),
            (-1488, "48895C2408574883EC208B01488BFAFFC8488BD983F814"),
            (-1436, "4863430848634B048B048289048A"),
            (-1135, "48634308F30F100482F30F59431448634304F30F110482"),
            (-652, "D4B7A202"),
            (-620, "01B9A202"),
        ]
    };

    internal static DrlBuildMapping Steam479 { get; } = Steam with
    {
        BuildName = "Steam 6.479.874.0", PeTimestamp = 0x6AE1301C, SizeOfImage = 0xB3EE000,
        RenderProxyVtableRva = 0x6EDC5D0,
        PlayerRenderModelVtableRva = 0x6FC54B8,
        CarSceneVtableRva = 0x65D2458,
        SceneControlVtableRva = 0x6FC2730,
        PoseVtableRva = 0x6492BE8,
        PoseControlVtableRva = 0x6493418,
        CarRenderModelWrapperVtableRva = 0x65E44C8,
        CarModelInstanceVtableRva = 0x6492F08,
        CarModelResourceVtableRva = 0x6492D78,
        MaterialVtableRva = 0x66097D0,
        MaterialControlVtableRva = 0x6493350,
        ColorParameterVtableRva = 0x65964F8,
        FloatParameterVtableRva = 0x6596538,
        BoolParameterVtableRva = 0x6596578,
        VectorParameterVtableRva = 0x6596678,
        TextureParameterVtableRva = 0x65966F8,
        TriggerParameterVtableRva = 0x65967B8,
        TextureResourceVtableRva = 0x6595E90,
        ConstantBufferVtableRva = 0x6604830,
        LightEvaluatorRva = 0x2AAE030,
        LightVehicleVtableRva = 0x64C1EB0,
        UploadRva = 0x15011F0,
        WalkRva = 0x1501760,
        AllocatorGlobalRva = 0xA856388,
        FadeSignatures = [
            (576, "E88BFBFFFF"),
            (-169, "E8D4FAFFFF"),
            (-1488, "48895C2408574883EC208B01488BFAFFC8488BD983F814"),
            (-1436, "4863430848634B048B048289048A"),
            (-1135, "48634308F30F100482F30F59431448634304F30F110482"),
            (-652, "94DAAA02"),
            (-620, "C1DBAA02"),
        ]
    };

    internal static DrlBuildMapping Xbox479 { get; } = Xbox with
    {
        BuildName = "Microsoft Store 3.479.874.0", PeTimestamp = 0x6AE12FDA, SizeOfImage = 0xB3D9000,
        RenderProxyVtableRva = 0x6EC8370,
        PlayerRenderModelVtableRva = 0x6FB1178,
        CarSceneVtableRva = 0x65BD430,
        SceneControlVtableRva = 0x6FAE3F0,
        PoseVtableRva = 0x647D9E8,
        PoseControlVtableRva = 0x647E218,
        CarRenderModelWrapperVtableRva = 0x65CF4C8,
        CarModelInstanceVtableRva = 0x647DD08,
        CarModelResourceVtableRva = 0x647DB78,
        MaterialVtableRva = 0x65F47D0,
        MaterialControlVtableRva = 0x647E150,
        ColorParameterVtableRva = 0x65814B8,
        FloatParameterVtableRva = 0x65814F8,
        BoolParameterVtableRva = 0x6581538,
        VectorParameterVtableRva = 0x6581638,
        TextureParameterVtableRva = 0x65816B8,
        TriggerParameterVtableRva = 0x6581778,
        TextureResourceVtableRva = 0x6580E50,
        ConstantBufferVtableRva = 0x65EF838,
        LightEvaluatorRva = 0x2A2ED70,
        LightVehicleVtableRva = 0x64ACCB0,
        UploadRva = 0x1488910,
        WalkRva = 0x1488E80,
        AllocatorGlobalRva = 0xA84D6B0,
        FadeSignatures = [
            (576, "E88BFBFFFF"),
            (-169, "E8D4FAFFFF"),
            (-1488, "48895C2408574883EC208B01488BFAFFC8488BD983F814"),
            (-1436, "4863430848634B048B048289048A"),
            (-1135, "48634308F30F100482F30F59431448634304F30F110482"),
            (-652, "D4E7A202"),
            (-620, "01E9A202"),
        ]
    };

    internal static DrlBuildMapping Steam483 { get; } = Steam479 with
    {
        BuildName = "Steam 6.483.970.0", PeTimestamp = 0x6AEA6132, SizeOfImage = 0xB3FD000,
        RenderProxyVtableRva = 0x6A56BF0,
        PlayerRenderModelVtableRva = 0x66E1230,
        CarSceneVtableRva = 0x6A9DAE0,
        SceneControlVtableRva = 0x66DD3C8,
        PoseVtableRva = 0x6A25D58,
        PoseControlVtableRva = 0x66E5080,
        CarRenderModelWrapperVtableRva = 0x6AAF2B0,
        CarModelInstanceVtableRva = 0x6A26000,
        CarModelResourceVtableRva = 0x6A25EA0,
        MaterialVtableRva = 0x6AD3B48,
        MaterialControlVtableRva = 0x66DD490,
        ColorParameterVtableRva = 0x6A679C8,
        FloatParameterVtableRva = 0x6A67A08,
        BoolParameterVtableRva = 0x6A67A48,
        VectorParameterVtableRva = 0x6A67B48,
        TextureParameterVtableRva = 0x6A67BC8,
        TriggerParameterVtableRva = 0x6A67C88,
        TextureResourceVtableRva = 0x6A677C0,
        ConstantBufferVtableRva = 0x6ACEC10,
        LightEvaluatorRva = 0x2995CA0,
        LightVehicleVtableRva = 0x67FACA8,
        UploadRva = 0x39EA420,
        WalkRva = 0x39EA990,
        AllocatorGlobalRva = 0xAA6C398,
        FadeSignatures = [
            (576, "E88BFBFFFF"),
            (-169, "E8D4FAFFFF"),
            (-1488, "48895C2408574883EC208B01488BFAFFC8488BD983F814"),
            (-1436, "4863430848634B048B048289048A"),
            (-1135, "48634308F30F100482F30F59431448634304F30F110482"),
            (-652, "04579902"),
            (-620, "31589902"),
        ]
    };

    internal static DrlBuildMapping Xbox483 { get; } = Xbox479 with
    {
        BuildName = "Microsoft Store 3.483.970.0", PeTimestamp = 0x6AEA60EB, SizeOfImage = 0xB3E7000,
        RenderProxyVtableRva = 0x6A43F90,
        PlayerRenderModelVtableRva = 0x66CCE70,
        CarSceneVtableRva = 0x6A8AEB8,
        SceneControlVtableRva = 0x66C9008,
        PoseVtableRva = 0x6A131E8,
        PoseControlVtableRva = 0x66D0CC0,
        CarRenderModelWrapperVtableRva = 0x6A9C670,
        CarModelInstanceVtableRva = 0x6A13490,
        CarModelResourceVtableRva = 0x6A13330,
        MaterialVtableRva = 0x6AC0EF8,
        MaterialControlVtableRva = 0x66C90D0,
        ColorParameterVtableRva = 0x6A54D88,
        FloatParameterVtableRva = 0x6A54DC8,
        BoolParameterVtableRva = 0x6A54E08,
        VectorParameterVtableRva = 0x6A54F08,
        TextureParameterVtableRva = 0x6A54F88,
        TriggerParameterVtableRva = 0x6A55048,
        TextureResourceVtableRva = 0x6A54B80,
        ConstantBufferVtableRva = 0x6ABBFC0,
        LightEvaluatorRva = 0x2929660,
        LightVehicleVtableRva = 0x67E7AA0,
        UploadRva = 0x39829D0,
        WalkRva = 0x3982F40,
        AllocatorGlobalRva = 0xAA62BD0,
        FadeSignatures = [
            (576, "E88BFBFFFF"),
            (-169, "E8D4FAFFFF"),
            (-1488, "48895C2408574883EC208B01488BFAFFC8488BD983F814"),
            (-1436, "4863430848634B048B048289048A"),
            (-1135, "48634308F30F100482F30F59431448634304F30F110482"),
            (-652, "C4909202"),
            (-620, "F1919202"),
        ]
    };

    internal static DrlBuildMapping Steam498 { get; } = Steam483 with
    {
        BuildName = "Steam 6.498.592.0", PeTimestamp = 0x6B05E3C7, SizeOfImage = 0xB418000,
        RenderProxyVtableRva = 0x6EF3BD0,
        PlayerRenderModelVtableRva = 0x6FDCD00,
        CarSceneVtableRva = 0x65E8A88,
        SceneControlVtableRva = 0x6FD9F70,
        PoseVtableRva = 0x64A8CD8,
        PoseControlVtableRva = 0x64A9508,
        CarRenderModelWrapperVtableRva = 0x65FAB08,
        CarModelInstanceVtableRva = 0x64A8FF8,
        CarModelResourceVtableRva = 0x64A8E68,
        MaterialVtableRva = 0x661FE10,
        MaterialControlVtableRva = 0x64A9440,
        ColorParameterVtableRva = 0x65ACAF8,
        FloatParameterVtableRva = 0x65ACB38,
        BoolParameterVtableRva = 0x65ACB78,
        VectorParameterVtableRva = 0x65ACC78,
        TextureParameterVtableRva = 0x65ACCF8,
        TriggerParameterVtableRva = 0x65ACDB8,
        TextureResourceVtableRva = 0x65AC490,
        ConstantBufferVtableRva = 0x661AE78,
        LightEvaluatorRva = 0x2AB9820,
        LightVehicleVtableRva = 0x64D8320,
        UploadRva = 0x1504190,
        WalkRva = 0x1504700,
        AllocatorGlobalRva = 0xA87E418,
        FadeSignatures = [
            (576, "E88BFBFFFF"),
            (-169, "E8D4FAFFFF"),
            (-1488, "48895C2408574883EC208B01488BFAFFC8488BD983F814"),
            (-1436, "4863430848634B048B048289048A"),
            (-1135, "48634308F30F100482F30F59431448634304F30F110482"),
            (-652, "8492AB02"),
            (-620, "B193AB02"),
        ]
    };

    internal static DrlBuildMapping Xbox498 { get; } = Xbox483 with
    {
        BuildName = "Microsoft Store 3.498.592.0", PeTimestamp = 0x6B05E3B4, SizeOfImage = 0xB405000,
        RenderProxyVtableRva = 0x6EE1E60,
        PlayerRenderModelVtableRva = 0x6FCAF40,
        CarSceneVtableRva = 0x65D5C18,
        SceneControlVtableRva = 0x6FC8180,
        PoseVtableRva = 0x6495C48,
        PoseControlVtableRva = 0x6496478,
        CarRenderModelWrapperVtableRva = 0x65E7C88,
        CarModelInstanceVtableRva = 0x6495F68,
        CarModelResourceVtableRva = 0x6495DD8,
        MaterialVtableRva = 0x660CFA0,
        MaterialControlVtableRva = 0x64963B0,
        ColorParameterVtableRva = 0x6599C78,
        FloatParameterVtableRva = 0x6599CB8,
        BoolParameterVtableRva = 0x6599CF8,
        VectorParameterVtableRva = 0x6599DF8,
        TextureParameterVtableRva = 0x6599E78,
        TriggerParameterVtableRva = 0x6599F38,
        TextureResourceVtableRva = 0x6599610,
        ConstantBufferVtableRva = 0x6608008,
        LightEvaluatorRva = 0x2A3AD10,
        LightVehicleVtableRva = 0x64C5280,
        UploadRva = 0x148BAB0,
        WalkRva = 0x148C020,
        AllocatorGlobalRva = 0xA877770,
        FadeSignatures = [
            (576, "E88BFBFFFF"),
            (-169, "E8D4FAFFFF"),
            (-1488, "48895C2408574883EC208B01488BFAFFC8488BD983F814"),
            (-1436, "4863430848634B048B048289048A"),
            (-1135, "48634308F30F100482F30F59431448634304F30F110482"),
            (-652, "74A7A302"),
            (-620, "A1A8A302"),
        ]
    };

    internal static DrlBuildMapping? ForProfile(GameBuildProfile profile) =>
        new[] { Steam, Xbox, Steam479, Xbox479, Steam483, Xbox483, Steam498, Xbox498 }.FirstOrDefault(mapping =>
            mapping.BuildName == profile.Name && mapping.PeTimestamp == profile.PeTimestamp &&
            mapping.SizeOfImage == profile.SizeOfImage &&
            mapping.LightEvaluatorRva == profile.LightEvaluatorRva &&
            mapping.LightVehicleVtableRva == profile.LightVehicleVtableRva);
}
