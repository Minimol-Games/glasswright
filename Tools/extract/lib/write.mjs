// Escrita determinística de JSON: objetos indentados, listas de primitivos numa linha só
// (polígonos ficam compactos e o diff continua legível). Ordem das chaves preservada.
import { mkdirSync, writeFileSync } from "node:fs";
import { dirname } from "node:path";

// inline: nomes de chaves cujas listas saem com um item por linha, cada item em JSON compacto
// (ex.: as peças do golden dos cortes; um objeto por linha encolhe o arquivo e o diff segue legível).
export function stringify(value, indent = "", inline = null) {
  const next = indent + "  ";
  if (value === undefined) return "null";
  if (value === null || typeof value !== "object") return JSON.stringify(value);
  if (Array.isArray(value)) {
    if (value.length === 0) return "[]";
    if (value.every((x) => x === null || typeof x !== "object")) return "[" + value.map((x) => JSON.stringify(x)).join(",") + "]";
    if (value.every((x) => Array.isArray(x) && x.every((y) => y === null || typeof y !== "object")))
      return "[\n" + value.map((x) => next + stringify(x, next, inline)).join(",\n") + "\n" + indent + "]";
    return "[\n" + value.map((x) => next + stringify(x, next, inline)).join(",\n") + "\n" + indent + "]";
  }
  const keys = Object.keys(value).filter((k) => value[k] !== undefined); // como JSON.stringify: undefined some
  if (keys.length === 0) return "{}";
  const item = (k) => inline && inline.has(k) && Array.isArray(value[k]) && value[k].length
    ? "[\n" + value[k].map((x) => next + "  " + JSON.stringify(x)).join(",\n") + "\n" + next + "]"
    : stringify(value[k], next, inline);
  return "{\n" + keys.map((k) => next + JSON.stringify(k) + ": " + item(k)).join(",\n") + "\n" + indent + "}";
}

export function writeJson(path, data, inline = null) {
  mkdirSync(dirname(path), { recursive: true });
  writeFileSync(path, stringify(data, "", inline ? new Set(inline) : null) + "\n", "utf8");
}
