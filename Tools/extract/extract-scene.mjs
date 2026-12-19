// Exporta o layout 3D dos três cômodos da casa (frente, oficina, pátio) para
// Assets/_Glasswright/Data/Html/scene/<cômodo>.json, base da tabela de correspondência com o Kenney
// (CONVENCOES §13) e das câmeras/luzes por hora (C01–C04).
//
// Para cada cômodo: câmera, enquadramento "home", ambientes por hora (ENV), navegação, estações
// (com caixa de clique em coordenadas de mundo), luzes e todas as malhas (geometria, transformação,
// caixa de mundo, material e a estação a que pertencem). Unidades em metros, como no three.js.
//
// Uso: node extract-scene.mjs
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { safeJson } from "./lib/json.mjs";
import { writeJson } from "./lib/write.mjs";

const outDir = resolve(repoRoot, "Assets", "_Glasswright", "Data", "Html", "scene");

// Roda dentro da página: lê window.__blk.ROOMS e devolve dados puros.
function dumpRooms() {
  const { ROOMS, THREE } = window.__blk;
  const r4 = (x) => Math.round(x * 1e4) / 1e4;
  const v3 = (v) => [r4(v.x), r4(v.y), r4(v.z)];
  const hex = (c) => (c && c.isColor ? "#" + c.getHexString() : null);
  const box = (b) => (b && !b.isEmpty() ? { min: v3(b.min), max: v3(b.max) } : null);
  const worldBox = (o) => box(new THREE.Box3().setFromObject(o));
  const path = (o) => { const p = []; for (let x = o; x && !x.isScene; x = x.parent) p.unshift(x.name || x.type); return p.join("/"); };

  const geomParams = (g) => {
    if (!g) return null;
    const p = g.parameters ? { ...g.parameters } : {};
    for (const k of Object.keys(p)) if (typeof p[k] === "object") delete p[k]; // shapes/curvas: fica só o tipo
    return { type: g.type, ...p };
  };
  const material = (m) => {
    if (!m) return null;
    if (Array.isArray(m)) return m.map(material);
    return {
      type: m.type, name: m.name || undefined, color: hex(m.color), emissive: hex(m.emissive),
      emissiveIntensity: m.emissiveIntensity, roughness: m.roughness, metalness: m.metalness,
      opacity: m.opacity, transparent: m.transparent || undefined, side: m.side, map: !!m.map || undefined,
      blending: m.blending !== 1 ? m.blending : undefined,
    };
  };
  const light = (l) => ({
    type: l.type, name: l.name || undefined, path: path(l), position: v3(l.getWorldPosition(new THREE.Vector3())),
    color: hex(l.color), groundColor: hex(l.groundColor), intensity: r4(l.intensity),
    distance: l.distance, decay: l.decay, angle: l.angle !== undefined ? r4(l.angle) : undefined,
    penumbra: l.penumbra, castShadow: l.castShadow || undefined,
    target: l.target ? v3(l.target.getWorldPosition(new THREE.Vector3())) : undefined,
  });

  const out = {};
  for (const [id, room] of Object.entries(ROOMS)) {
    room.scene.updateMatrixWorld(true);

    // Estação de cada objeto: o grupo da estação é ancestral da malha.
    const stationOf = new Map();
    for (const s of room.stations) if (s.group) s.group.traverse((o) => { if (!stationOf.has(o)) stationOf.set(o, s.id); });

    const lights = [], meshes = [];
    room.scene.traverse((o) => {
      if (o.isLight) lights.push(light(o));
      if (!(o.isMesh || o.isPoints || o.isLine || o.isSprite)) return;
      const q = o.getWorldQuaternion(new THREE.Quaternion());
      const e = new THREE.Euler().setFromQuaternion(q, "YXZ");
      meshes.push({
        path: path(o), kind: o.type, visible: o.visible, station: stationOf.get(o) ?? null,
        geometry: geomParams(o.geometry), material: material(o.material),
        position: v3(o.getWorldPosition(new THREE.Vector3())),
        rotationYXZ: [r4(e.x), r4(e.y), r4(e.z)],
        scale: v3(o.getWorldScale(new THREE.Vector3())),
        bounds: worldBox(o), castShadow: o.castShadow || undefined, receiveShadow: o.receiveShadow || undefined,
      });
    });

    const cam = room.cam;
    out[id] = {
      id, code: room.code, name: room.name,
      camera: { position: v3(cam.position), fov: cam.fov, near: cam.near, far: cam.far, quaternion: [r4(cam.quaternion.x), r4(cam.quaternion.y), r4(cam.quaternion.z), r4(cam.quaternion.w)] },
      home: room.home, view: room.view, parallax: room.par, NAV: room.NAV, doors: room.doors, first: room.first,
      ENV: room.ENV,
      stations: room.stations.map((s) => ({
        id: s.id, name: s.name, kind: s.kind, to: s.to,
        group: s.group ? path(s.group) : null,
        bounds: s.group ? worldBox(s.group) : null,
        box: s.box && s.box.isBox3 ? box(s.box) : s.box,
        proxy: s.proxy && s.proxy.isObject3D ? worldBox(s.proxy) : null,
        // Enquadramento de perto das estações "zoom" (Pf: ei(Sn(), n.cam, 0.6)) e a legenda, quando é texto fixo.
        cam: s.cam && s.cam.pos ? { pos: v3(s.cam.pos), tgt: v3(s.cam.tgt), fov: s.cam.fov } : null,
        caption: typeof s.caption === "string" ? s.caption : s.caption ? "(função)" : null,
      })),
      lights, meshes,
    };
  }
  return out;
}

const { browser, page } = await openGame();
try {
  const rooms = await page.evaluate(`(() => (${safeJson.toString()})((${dumpRooms.toString()})()))()`);
  for (const [id, data] of Object.entries(rooms)) {
    writeJson(resolve(outDir, `${id}.json`), data);
    console.log(`${id}: ${data.stations.length} estações, ${data.lights.length} luzes, ${data.meshes.length} malhas`);
  }
} finally {
  await browser.close();
}
