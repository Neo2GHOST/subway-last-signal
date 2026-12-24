using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Material front end: builds and caches StandardMaterial3D from pattern name + uv scale.
/// </summary>
public static class Mats
{
	private static readonly Dictionary<string, StandardMaterial3D> Cache = new();
	private static readonly Dictionary<string, Image[]> ImgCache = new();
	private static readonly Dictionary<string, StandardMaterial3D> Simple = new();

	/// <summary>Shorthand tiling: how many texture repeats per metre.</summary>
	public static Vector2 S(float x, float y = float.NaN) => new(x, float.IsNaN(y) ? x : y);

	public static StandardMaterial3D Surface(string key, Vector2 uvScale, Color tint, float bump = 1f,
		float roughMix = 1f, Color? emission = null, float emissionEnergy = 0f)
	{
		string ck = $"{key}|{uvScale.X:0.###}|{uvScale.Y:0.###}|{tint.ToHtml()}|{bump:0.##}|{roughMix:0.##}|{(emission.HasValue ? emission.Value.ToHtml() : "-")}|{emissionEnergy:0.###}";
		if (Cache.TryGetValue(ck, out StandardMaterial3D hit)) return hit;

		if (!ImgCache.TryGetValue(key, out Image[] imgs))
		{
			imgs = Patterns.Get(key).Build();
			ImgCache[key] = imgs;
		}

		var m = new StandardMaterial3D
		{
			AlbedoColor = tint,
			AlbedoTexture = ImageTexture.CreateFromImage(imgs[0]),
			RoughnessTexture = ImageTexture.CreateFromImage(imgs[1]),
			NormalEnabled = true,
			NormalTexture = ImageTexture.CreateFromImage(imgs[2]),
			NormalScale = bump,
			Roughness = roughMix,
			Metallic = 0f,
			SpecularMode = BaseMaterial3D.SpecularModeEnum.SchlickGgx
		};
		if (emission.HasValue && emissionEnergy > 0f)
		{
			m.EmissionEnabled = true;
			m.Emission = emission.Value;
			m.EmissionEnergyMultiplier = emissionEnergy;
		}
		m.Uv1Scale = new Vector3(uvScale.X, uvScale.Y, 1f);
		Cache[ck] = m;
		return m;
	}

	/// <summary>Flat unlit colour (screens, glows, skyless backdrops).</summary>
	public static StandardMaterial3D Unlit(Color c, bool vertexColors = false)
	{
		string ck = $"u|{c.ToHtml()}|{vertexColors}";
		if (Simple.TryGetValue(ck, out StandardMaterial3D hit)) return hit;
		var m = new StandardMaterial3D { AlbedoColor = c, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
		if (vertexColors) m.VertexColorUseAsAlbedo = true;
		Simple[ck] = m;
		return m;
	}

	/// <summary>Plain shaded colour. Cached: the station reuses a few hundred of these.</summary>
	public static StandardMaterial3D Lit(Color c, float rough = 0.7f, float metal = 0f, bool vertexColors = false,
		bool doubleSided = false)
	{
		string ck = $"l|{c.ToHtml()}|{rough:0.###}|{metal:0.###}|{vertexColors}|{doubleSided}";
		if (Simple.TryGetValue(ck, out StandardMaterial3D hit)) return hit;
		var m = new StandardMaterial3D { AlbedoColor = c, Roughness = rough, Metallic = metal };
		if (vertexColors) m.VertexColorUseAsAlbedo = true;
		if (doubleSided) m.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
		Simple[ck] = m;
		return m;
	}

	public static StandardMaterial3D Emissive(Color c, float energy = 2f, bool doubleSided = false)
	{
		var m = new StandardMaterial3D
		{
			AlbedoColor = c * 0.25f,
			Roughness = 0.4f,
			EmissionEnabled = true,
			Emission = c,
			EmissionEnergyMultiplier = energy
		};
		if (doubleSided) m.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
		return m;
	}

	/// <summary>Additive material for sparks, glow quads and smoke wisps.</summary>
	public static StandardMaterial3D Additive(Texture2D tex = null, Color? tint = null, bool vertexColors = true,
		bool depthWrite = false, bool billboard = false)
	{
		var m = new StandardMaterial3D
		{
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
			BlendMode = BaseMaterial3D.BlendModeEnum.Add,
			AlbedoColor = tint ?? Colors.White,
			AlbedoTexture = tex,
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
			CullMode = BaseMaterial3D.CullModeEnum.Disabled,
			VertexColorUseAsAlbedo = vertexColors
		};
		if (!depthWrite) m.DepthDrawMode = BaseMaterial3D.DepthDrawModeEnum.Disabled;
		if (billboard) m.BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled;
		return m;
	}

	/// <summary>Alpha-blended billboard for soft smoke puffs (keeps the dark look of dust).</summary>
	public static StandardMaterial3D Soft(Texture2D tex, Color? tint = null, bool billboard = true)
	{
		var m = new StandardMaterial3D
		{
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
			AlbedoColor = tint ?? Colors.White,
			AlbedoTexture = tex,
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
			CullMode = BaseMaterial3D.CullModeEnum.Disabled,
			VertexColorUseAsAlbedo = true,
			DepthDrawMode = BaseMaterial3D.DepthDrawModeEnum.Disabled
		};
		if (billboard) m.BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled;
		return m;
	}

	public static StandardMaterial3D Alpha(Texture2D tex = null, Color? tint = null, float rough = 0.6f,
		bool vertexColors = false, bool unshaded = false, bool doubleSided = true)
	{
		var m = new StandardMaterial3D
		{
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
			AlbedoColor = tint ?? Colors.White,
			AlbedoTexture = tex,
			Roughness = rough
		};
		if (unshaded) m.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
		if (vertexColors) m.VertexColorUseAsAlbedo = true;
		if (doubleSided) m.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
		return m;
	}
}


