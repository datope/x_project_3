/**
 * Carves PNG / JPEG blobs out of a binary file (FBX often embeds textures).
 * Usage: node extract-embedded-images.mjs <input.fbx> <outputDir>
 */
import fs from "fs";
import path from "path";

const PNG_SIG = Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]);
const JPEG_START = Buffer.from([0xff, 0xd8, 0xff]);

function extractPngs(buf) {
	const chunks = [];
	let i = 0;
	while (i < buf.length) {
		const j = buf.indexOf(PNG_SIG, i);
		if (j === -1) break;
		let pos = j + 8;
		let end = -1;
		let ok = true;
		while (pos + 12 <= buf.length) {
			const len = buf.readUInt32BE(pos);
			const type = buf.subarray(pos + 4, pos + 8).toString("ascii");
			if (len > 0x10000000) {
				ok = false;
				break;
			}
			pos += 8;
			if (pos + len + 4 > buf.length) {
				ok = false;
				break;
			}
			pos += len + 4;
			if (type === "IEND") {
				end = pos;
				break;
			}
		}
		if (ok && end > j) {
			chunks.push(buf.subarray(j, end));
			i = end;
		} else {
			i = j + 1;
		}
	}
	return chunks;
}

function extractJpegs(buf) {
	const chunks = [];
	let i = 0;
	while (i < buf.length) {
		const j = buf.indexOf(JPEG_START, i);
		if (j === -1) break;
		const endMarker = buf.indexOf(Buffer.from([0xff, 0xd9]), j + 3);
		if (endMarker === -1) {
			i = j + 1;
			continue;
		}
		const slice = buf.subarray(j, endMarker + 2);
		if (slice.length >= 500 && slice.length < 80 * 1024 * 1024) {
			chunks.push(slice);
			i = endMarker + 2;
		} else {
			i = j + 1;
		}
	}
	return chunks;
}

function hashShort(buf) {
	let h = 0;
	const n = Math.min(buf.length, 4096);
	for (let i = 0; i < n; i++) h = (h * 31 + buf[i]) | 0;
	return (h >>> 0).toString(16);
}

const input = process.argv[2];
const outDir = process.argv[3];
if (!input || !outDir) {
	console.error("Usage: node extract-embedded-images.mjs <file.fbx|glb|bin> <outputDir>");
	process.exit(1);
}

const buf = fs.readFileSync(input);
fs.mkdirSync(outDir, { recursive: true });

const pngs = extractPngs(buf);
const jpgs = extractJpegs(buf);

let n = 0;
const seen = new Set();
function save(ext, data) {
	const key = hashShort(data) + "_" + data.length;
	if (seen.has(key)) return;
	seen.add(key);
	const name = `embedded_${String(n).padStart(3, "0")}_${key}.${ext}`;
	fs.writeFileSync(path.join(outDir, name), data);
	console.log("wrote", name, data.length, "bytes");
	n++;
}

for (const p of pngs) save("png", p);
for (const p of jpgs) save("jpg", p);

console.log("Done. PNG:", pngs.length, "JPEG:", jpgs.length, "unique saved:", n, "->", outDir);
