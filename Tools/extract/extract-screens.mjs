// Exporta o layout 3D das telas 3D da casa (por enquanto a correspondência, V03) para
// Assets/_Glasswright/Data/Html/scene/<tela>.json, como o extract-scene.mjs faz com os cômodos (C11).
//
// Para cada tela: câmera (camDef e a câmera montada), luzes e todas as malhas (geometria, transformação, caixa de
// mundo, material, visibilidade). A tela é aberta pelo próprio jogo (__blk.go), que a monta na 1ª visita.
// Unidades em metros, como no three.js.
//
// Uso: node extract-screens.mjs
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { safeJson } from "./lib/json.mjs";
import { writeJson } from "./lib/write.mjs";

const outDir = resolve(repoRoot, "Assets", "_Glasswright", "Data", "Html", "scene");
const SCREENS = ["correio"];

// Roda dentro da página: lê a tela já montada (GWdbg().cr[id]) e devolve dados puros.
function dumpScreen(id) {
  const { THREE } = window.__blk;
  const n = window.__blk.GWdbg().cr[id];
  const r4 = (x) => Math.round(x * 1e4) / 1e4;
  const v3 = (v) => [r4(v.x), r4(v.y), r4(v.z)];
  const hex = (c) => (c && c.isColor ? "#" + c.getHexString() : null);
  const box = (b) => (b && !b.isEmpty() ? { min: v3(b.min), max: v3(b.max) } : null);
  const worldBox = (o) => box(new THREE.Box3().setFromObject(o));
  const path = (o) => { const p = []; for (let x = o; x && !x.isScene; x = x.parent) p.unshift(x.name || x.type); return p.join("/"); };
  const geomParams = (g) => {
    if (!g) return null;
    const p = g.parameters ? { ...g.parameters } : {};
    for (const k of Object.keys(p)) if (typeof p[k] === "object") delete p[k];
    return { type: g.type, ...p };
  };
  const material = (m) => {
    if (!m) return null;
    if (Array.isArray(m)) return m.map(material);
    return {
      type: m.type, name: m.name || undefined, color: hex(m.color), emissive: hex(m.emissive),
      emissiveIntensity: m.emissiveIntensity, roughness: m.roughness, metalness: m.metalness,
      opacity: m.opacity, transparent: m.transparent || undefined, side: m.side, map: !!m.map || undefined,
    };
  };
  const light = (l) => ({
    type: l.type, path: path(l), position: v3(l.getWorldPosition(new THREE.Vector3())),
    color: hex(l.color), groundColor: hex(l.groundColor), intensity: r4(l.intensity),
    distance: l.distance, decay: l.decay, angle: l.angle !== undefined ? r4(l.angle) : undefined,
    penumbra: l.penumbra, castShadow: l.castShadow || undefined,
    target: l.target ? v3(l.target.getWorldPosition(new THREE.Vector3())) : undefined,
  });
  n.scene.updateMatrixWorld(true);
  const lights = [], meshes = [];
  n.scene.traverse((o) => {
    if (o.isLight) lights.push(light(o));
    if (!(o.isMesh || o.isPoints || o.isLine || o.isSprite)) return;
    const q = o.getWorldQuaternion(new THREE.Quaternion());
    const e = new THREE.Euler().setFromQuaternion(q, "YXZ");
    let visible = true;
    for (let x = o; x && !x.isScene; x = x.parent) if (!x.visible) visible = false;
    meshes.push({
      path: path(o), kind: o.type, visible, geometry: geomParams(o.geometry), material: material(o.material),
      position: v3(o.getWorldPosition(new THREE.Vector3())), rotationYXZ: [r4(e.x), r4(e.y), r4(e.z)],
      scale: v3(o.getWorldScale(new THREE.Vector3())), bounds: worldBox(o),
    });
  });
  const cam = n.cam || n.camera;
  return {
    id, code: n.code, name: n.name, station: n.station, room: n.room || null, camDef: n.camDef,
    camera: cam ? { type: cam.type, position: v3(cam.position), zoom: cam.zoom, near: cam.near, far: cam.far,
      left: cam.left, right: cam.right, top: cam.top, bottom: cam.bottom,
      quaternion: [r4(cam.quaternion.x), r4(cam.quaternion.y), r4(cam.quaternion.z), r4(cam.quaternion.w)] } : null,
    lights, meshes,
  };
}

const { browser, page } = await openGame();
try {
  for (const id of SCREENS) {
    // O jogo abre no menu; a casa precisa estar de pé para a tela ser montada.
    await page.evaluate(() => { const G = window.__blk.GW; G.toHouse ? G.toHouse() : G.hide(); });
    await page.waitForTimeout(3000);
    await page.evaluate((s) => window.__blk.go(s), id);
    await page.waitForFunction((s) => { const n = window.__blk.GWdbg().cr[s]; return n && n.built && n.scene; }, id, { timeout: 30000 });
    await page.waitForTimeout(1500);
    const data = await page.evaluate(`(() => (${safeJson.toString()})((${dumpScreen.toString()})(${JSON.stringify(id)})))()`);
    writeJson(resolve(outDir, `${id}.json`), data);
    console.log(`${id}: ${data.lights.length} luzes, ${data.meshes.length} malhas, câmera ${data.camera && data.camera.type}`);
  }
} finally {
  await browser.close();
}
