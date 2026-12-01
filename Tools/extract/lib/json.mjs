// Cópia "segura" de um valor JS para JSON, feita dentro da página (a função é serializada e
// avaliada lá). Remove funções, nós DOM, objetos do three.js e ciclos; Map/Set viram objeto/lista.
// Mantém a ordem de inserção das chaves (importa: a ordem aparece na tela, CONVENCOES §5).
export function safeJson(value) {
  const seen = new WeakSet();
  const walk = (v, depth) => {
    if (v === null || v === undefined) return null;
    const t = typeof v;
    if (t === "number") return Number.isFinite(v) ? (Object.is(v, -0) ? 0 : v) : null;
    if (t === "string" || t === "boolean") return v;
    if (t === "function" || t === "symbol" || t === "bigint") return undefined;
    if (depth > 40) return undefined;
    if (typeof Node !== "undefined" && v instanceof Node) return undefined;
    if (v.isObject3D || v.isMaterial || v.isTexture || v.isBufferGeometry) return undefined;
    if (seen.has(v)) return undefined;
    seen.add(v);
    let out;
    if (Array.isArray(v) || ArrayBuffer.isView(v)) {
      out = Array.from(v, (x) => { const w = walk(x, depth + 1); return w === undefined ? null : w; });
    } else if (v instanceof Map) {
      out = {};
      for (const [k, x] of v) { const w = walk(x, depth + 1); if (w !== undefined) out[String(k)] = w; }
    } else if (v instanceof Set) {
      out = [...v].map((x) => walk(x, depth + 1)).filter((x) => x !== undefined);
    } else {
      out = {};
      for (const k of Object.keys(v)) { const w = walk(v[k], depth + 1); if (w !== undefined) out[k] = w; }
    }
    seen.delete(v);
    return out;
  };
  return walk(value, 0);
}
