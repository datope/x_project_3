/**
 * Generates vmat files from kamaz_bortovoy.glb (factor-only materials).
 */
const fs = require('fs');
const path = require('path');

const GLB = process.argv[2] || 'C:/Users/ASUS/Downloads/kamaz_bortovoy.glb';
const OUT_DIR = process.argv[3] || 'C:/xproj/Assets/xcars/kamaz/mats';

function readGltfJson(buffer) {
  let o = 12;
  while (o < buffer.length) {
    const clen = buffer.readUInt32LE(o);
    const typ = buffer.slice(o + 4, o + 8).toString('ascii');
    o += 8;
    const chunk = buffer.slice(o, o + clen);
    o += clen;
    if (typ.slice(0, 4) === 'JSON') return JSON.parse(chunk.toString('utf8'));
  }
  throw new Error('No JSON chunk');
}

function slug(name, idx) {
  const s = String(name || `mat_${idx}`)
    .replace(/[^a-zA-Z0-9]+/g, '_')
    .replace(/^_|_$/g, '')
    .toLowerCase();
  return s || `mat_${idx}`;
}

/** 3ds Max export: wire_154215229 → RGB triplets 0–255 */
function wireRgbFromName(name) {
  const m = String(name).match(/^wire_(\d{9})$/i);
  if (!m) return null;
  const d = m[1];
  const r = parseInt(d.slice(0, 3), 10);
  const g = parseInt(d.slice(3, 6), 10);
  const b = parseInt(d.slice(6, 9), 10);
  if ([r, g, b].some((x) => Number.isNaN(x))) return null;
  return [r / 255, g / 255, b / 255, 1];
}

function fmt4(v) {
  return v.map((x) => Number(x).toFixed(6)).join(' ');
}

function buildVmat(opts) {
  const {
    translucent,
    tint,
    metal,
    rough,
    opacityScale,
  } = opts;

  const lines = [
    '// from kamaz_bortovoy.glb (no embedded textures; PBR factors only)',
    '',
    'Layer0',
    '{',
    '\tshader "shaders/complex.shader"',
    '',
    '\t//---- PBR ----',
    '\tF_SPECULAR 1',
  ];

  if (translucent) {
    lines.push(
      '',
      '\t//---- Translucent ----',
      '\tF_TRANSLUCENT 1',
    );
  }

  lines.push(
    '',
    '\t//---- Ambient Occlusion ----',
    '\tg_flAmbientOcclusionDirectDiffuse "1.000"',
    '\tg_flAmbientOcclusionDirectSpecular "1.000"',
    '\tTextureAmbientOcclusion "materials/default/default_ao.tga"',
    '',
    '\t//---- Color ----',
    '\tg_flModelTintAmount "1.000"',
    `\tg_vColorTint "[${fmt4(tint)}]"`,
    '\tTextureColor "materials/default/default_color.tga"',
    '',
    '\t//---- Fade ----',
    '\tg_flFadeExponent "1.000"',
    '',
    '\t//---- Fog ----',
    '\tg_bFogEnabled "1"',
    '',
    '\t//---- Metalness ----',
    `\tg_flMetalness "${metal.toFixed(6)}"`,
    '',
    '\t//---- Normal ----',
    '\tTextureNormal "materials/default/default_normal.tga"',
    '',
    '\t//---- Roughness ----',
    '\tg_flRoughnessScaleFactor "1.000"',
    `\tTextureRoughness "[${rough.toFixed(6)} ${rough.toFixed(6)} ${rough.toFixed(6)} 0.000000]"`,
  );

  if (translucent) {
    lines.push(
      '',
      '\t//---- Translucent ----',
      `\tg_flOpacityScale "${opacityScale.toFixed(6)}"`,
      '\tTextureTranslucency "materials/default/default_trans.tga"',
    );
  }

  lines.push(
    '',
    '\t//---- Texture Coordinates ----',
    '\tg_vTexCoordOffset "[0.000 0.000]"',
    '\tg_vTexCoordScale "[1.000 1.000]"',
    '\tg_vTexCoordScrollSpeed "[0.000 0.000]"',
    '',
    '\tSystemAttributes',
    '\t{',
    '\t\tWorldMappingWidth "128"',
    '\t\tWorldMappingHeight "128"',
    '\t}',
    '}',
  );

  return lines.join('\n');
}

function main() {
  const buf = fs.readFileSync(GLB);
  const gltf = readGltfJson(buf);
  const materials = gltf.materials || [];
  fs.mkdirSync(OUT_DIR, { recursive: true });

  const used = new Map();
  const manifest = [];

  materials.forEach((m, idx) => {
    const pbr = m.pbrMetallicRoughness || {};
    let base = pbr.baseColorFactor;
    if (!Array.isArray(base)) {
      const w = wireRgbFromName(m.name);
      if (w) base = w;
      else if (m.name && String(m.name).startsWith('wire_000')) base = [0, 0, 0, 1];
      else if (m.name && String(m.name).includes('255255255')) base = [1, 1, 1, 1];
      else base = [0.5, 0.5, 0.5, 1];
    }

    const tint = [base[0], base[1], base[2], base[3] ?? 1];
    const metal = pbr.metallicFactor ?? 0;
    const rough = pbr.roughnessFactor ?? 1;
    const blend = m.alphaMode === 'BLEND';
    const translucent = blend || (tint[3] < 0.999);
    const opacityScale = tint[3];

    let s = slug(m.name, idx);
    if (used.has(s)) {
      s = `${s}_${idx}`;
    }
    used.set(s, true);

    const vmatName = `${s}.vmat`;
    const vmatPath = path.join(OUT_DIR, vmatName);
    const body = buildVmat({
      translucent,
      tint,
      metal,
      rough,
      opacityScale: Math.max(0.001, Math.min(1, opacityScale)),
    });
    fs.writeFileSync(vmatPath, body, 'utf8');

    manifest.push({
      index: idx,
      gltf_name: m.name,
      vmat: `xcars/kamaz/mats/${vmatName}`,
      note: pbr.baseColorTexture ? 'has baseColorTexture' : 'factor only',
    });
  });

  fs.writeFileSync(
    path.join(OUT_DIR, '_manifest_from_glb.json'),
    JSON.stringify(
      {
        source_glb: GLB,
        warning:
          'GLB has no image textures; vmats use default_color + tint only. For real PBR maps, re-export glTF with textures embedded.',
        materials: manifest,
      },
      null,
      2,
    ),
    'utf8',
  );

  console.log(`Wrote ${materials.length} vmats to ${OUT_DIR}`);
}

main();
