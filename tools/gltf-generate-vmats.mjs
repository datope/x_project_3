/**
 * Generate s&box .vmat files from a glTF JSON (materials + image URIs).
 * Usage: node gltf-generate-vmats.mjs <scene.gltf> <contentRoot> <outDir>
 * contentRoot: path inside game content, e.g. xcars/lada_2107 (no trailing slash, no Assets/)
 */
import fs from "fs";
import path from "path";

// glTF "factor only" mats have no image files — use engine neutrals (not project soil textures).
const PLACEHOLDER_COLOR = "materials/default/default_color.tga";
const PLACEHOLDER_AO = "materials/default/default_ao.tga";
const PLACEHOLDER_NORMAL = "materials/default/default_normal.tga";
const PLACEHOLDER_ROUGH = "materials/default/default_rough.tga";

function sanitizeFileName(name) {
	return String(name || "material")
		.replace(/[<>:"/\\|?*\x00-\x1f]/g, "_")
		.replace(/\s+/g, "_")
		.trim() || "material";
}

function fmt(n, d = 6) {
	const x = Number(n);
	if (!Number.isFinite(x)) return "0.000000";
	return x.toFixed(d);
}

function buildVmat({ textureColor, tint, metal, note }) {
	const t = tint.map((v) => fmt(v));
	return `"Layer0"
{
	"shader"		"shaders/complex.shader_c"
	"F_SPECULAR"		"1"
	"g_flAmbientOcclusionDirectDiffuse"		"1.000000"
	"g_flAmbientOcclusionDirectSpecular"		"1.000000"
	"TextureAmbientOcclusion"		"${PLACEHOLDER_AO}"
	"g_flModelTintAmount"		"1.000000"
	"g_vColorTint"		"[${t[0]} ${t[1]} ${t[2]} ${t[3]}]"
	"TextureColor"		"${textureColor}"
	"g_flFadeExponent"		"1.000000"
	"g_bFogEnabled"		"1"
	"g_flDirectionalLightmapMinZ"		"0.050000"
	"g_flDirectionalLightmapStrength"		"1.000000"
	"g_flMetalness"		"${fmt(metal)}"
	"TextureNormal"		"${PLACEHOLDER_NORMAL}"
	"TextureRoughness"		"${PLACEHOLDER_ROUGH}"
	"g_nScaleTexCoordUByModelScaleAxis"		"0"
	"g_nScaleTexCoordVByModelScaleAxis"		"0"
	"g_vTexCoordOffset"		"[0.000 0.000]"
	"g_vTexCoordScale"		"[1.000 1.000]"
	"g_vTexCoordScrollSpeed"		"[0.000 0.000]"
	"SystemAttributes"
	{
		"WorldMappingWidth"		"128"
		"WorldMappingHeight"		"128"
	}
}
`;
}

const gltfPath = process.argv[2];
const contentRoot = (process.argv[3] || "").replace(/\\/g, "/").replace(/^\/+|\/+$/g, "");
const outDir = process.argv[4];

if (!gltfPath || !outDir || !contentRoot) {
	console.error(
		"Usage: node gltf-generate-vmats.mjs <scene.gltf> <contentRoot> <outDir>\n" +
			"Example: node gltf-generate-vmats.mjs scene.gltf xcars/lada_2107 ./materials_from_gltf"
	);
	process.exit(1);
}

const gltfDir = path.dirname(path.resolve(gltfPath));
const doc = JSON.parse(fs.readFileSync(gltfPath, "utf8"));
const images = doc.images || [];
const textures = doc.textures || [];
const materials = doc.materials || [];

function resolveTextureUri(texIndex) {
	if (texIndex === undefined || texIndex === null) return null;
	const tex = textures[texIndex];
	if (!tex) return null;
	const img = images[tex.source];
	if (!img || !img.uri) return null;
	const rel = img.uri.replace(/\\/g, "/");
	return `${contentRoot}/${rel}`;
}

const manifest = [];

for (let i = 0; i < materials.length; i++) {
	const m = materials[i];
	const name = m.name || `material_${i}`;
	const pbr = m.pbrMetallicRoughness || {};
	const factors = pbr.baseColorFactor || [1, 1, 1, 1];
	const metal = pbr.metallicFactor ?? 0;
	const rough = pbr.roughnessFactor ?? 0.5;

	let textureColor = PLACEHOLDER_COLOR;
	let tint = [...factors];

	if (pbr.baseColorTexture && pbr.baseColorTexture.index !== undefined) {
		const uri = resolveTextureUri(pbr.baseColorTexture.index);
		if (uri) {
			textureColor = uri;
			tint = [1, 1, 1, 0];
		}
	}

	const body = buildVmat({ textureColor, tint, metal });
	const fname = sanitizeFileName(name) + ".vmat";
	const outPath = path.join(outDir, fname);
	fs.mkdirSync(outDir, { recursive: true });
	fs.writeFileSync(outPath, body, "utf8");
	manifest.push({
		index: i,
		gltfName: name,
		file: fname,
		textureColor,
		tint: factors,
		metallicFactor: metal,
		roughnessFactor: rough,
		alphaMode: m.alphaMode || "OPAQUE",
		note:
			m.emissiveFactor && (m.emissiveFactor[0] || m.emissiveFactor[1] || m.emissiveFactor[2])
				? `emissive in glTF [${m.emissiveFactor.map(fmt).join(", ")}] — в complex.shader доработай сам при необходимости`
				: "",
	});
	console.log("wrote", fname);
}

const manPath = path.join(outDir, "_gltf_materials_manifest.json");
fs.writeFileSync(manPath, JSON.stringify(manifest, null, 2), "utf8");
console.log("Manifest:", manPath);
console.log("Remap in ModelDoc: glTF material name -> xcars/lada_2107/materials_from_gltf/<file>.vmat");
