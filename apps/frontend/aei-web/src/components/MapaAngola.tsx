import { useEffect, useMemo, useState } from "react";

/* Mapa territorial — geoBoundaries ADM1 (2021, domínio público) como referência auxiliar
   (GEOGRAPHY_STRATEGY: não é fonte de verdade). Divisão em vigor: 21 províncias.
   O resultado CNE 2022 reflete a divisão do período (18 províncias). */

import { GEO_TO_API } from "../geo";

type Geometry =
  | { type: "Polygon"; coordinates: number[][][] }
  | { type: "MultiPolygon"; coordinates: number[][][][] };
type Feature = { properties: { shapeName: string }; geometry: Geometry };
type GeoJson = { features: Feature[] };

type Projection = {
  w: number; h: number;
  project: (lon: number, lat: number) => [number, number];
};

let geoPromise: Promise<GeoJson | null> | null = null;
function loadGeo(): Promise<GeoJson | null> {
  if (!geoPromise) {
    geoPromise = fetch(`${import.meta.env.BASE_URL}geo/ago-adm1.geojson`)
      .then(res => (res.ok ? (res.json() as Promise<GeoJson>) : null))
      .catch(() => null);
  }
  return geoPromise;
}

function projectGeo(geo: GeoJson): Projection {
  let minLon = 180, maxLon = -180, minLat = 90, maxLat = -90;
  const walk = (c: unknown) => {
    if (typeof c === "number") return;
    if (Array.isArray(c) && typeof c[0] === "number") {
      const [lon, lat] = c as number[];
      if (lon < minLon) minLon = lon;
      if (lon > maxLon) maxLon = lon;
      if (lat < minLat) minLat = lat;
      if (lat > maxLat) maxLat = lat;
      return;
    }
    if (Array.isArray(c)) c.forEach(walk);
  };
  geo.features.forEach(f => walk(f.geometry.coordinates));
  const lat0 = (minLat + maxLat) / 2;
  const kx = Math.cos((lat0 * Math.PI) / 180);
  const w = 1000;
  const spanLon = (maxLon - minLon) * kx;
  const spanLat = maxLat - minLat;
  const s = w / Math.max(spanLon, spanLat);
  const h = Math.round(spanLat * s);
  return {
    w, h,
    project: (lon, lat) => [(lon - minLon) * kx * s, (maxLat - lat) * s],
  };
}

function featurePath(f: Feature, projection: Projection): string {
  const ring = (coords: number[][]) =>
    coords.map((pt, i) => {
      const [x, y] = projection.project(pt[0], pt[1]);
      return `${i === 0 ? "M" : "L"}${x.toFixed(1)} ${y.toFixed(1)}`;
    }).join(" ") + " Z";
  if (f.geometry.type === "Polygon") return f.geometry.coordinates.map(ring).join(" ");
  return f.geometry.coordinates.map(poly => poly.map(ring).join(" ")).join(" ");
}

type Props = {
  selected: string | null;
  onSelect: (geoName: string | null) => void;
  /** variante reduzida para painéis da homepage */
  compact?: boolean;
};

export default function MapaAngola({ selected, onSelect, compact = false }: Props) {
  const [geo, setGeo] = useState<GeoJson | null>(null);
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    let alive = true;
    loadGeo().then(g => {
      if (!alive) return;
      if (g) setGeo(g);
      else setFailed(true);
    });
    return () => { alive = false; };
  }, []);

  const projection = useMemo(() => (geo ? projectGeo(geo) : null), [geo]);

  if (failed) {
    return (
      <p style={{ fontSize: "0.8rem", color: "var(--aei-muted)", lineHeight: 1.6, margin: 0 }}>
        Mapa indisponível — a geometria não foi carregada. Consulta a tabela territorial como alternativa.
      </p>
    );
  }
  if (!geo || !projection) {
    return <div className="aei-skel" style={{ height: compact ? 220 : 420, borderRadius: 12 }} aria-hidden />;
  }

  return (
    <svg
      viewBox={`0 0 ${projection.w} ${projection.h}`}
      style={compact
        ? { width: "100%", height: 220, display: "block" }
        : { width: "100%", height: "auto", display: "block" }}
      role="group"
      aria-label="Mapa das províncias de Angola — usa Tab para navegar e Enter para selecionar"
    >
      {geo.features.map((f, i) => {
        const name = f.properties.shapeName;
        const isSel = selected === name;
        const members = GEO_TO_API[name];
        return (
          <path
            key={name}
            d={featurePath(f, projection)}
            role="button"
            tabIndex={0}
            aria-pressed={isSel}
            aria-label={`Ver ${name}${members && members.length > 1 ? ` (${members.join(", ")})` : ""}`}
            onClick={() => onSelect(isSel ? null : name)}
            onKeyDown={e => {
              if (e.key === "Enter" || e.key === " ") {
                e.preventDefault();
                onSelect(isSel ? null : name);
              }
            }}
            className={isSel ? "geo-shape is-sel" : "geo-shape"}
            fill={i % 2 ? "var(--aei-fill-a)" : "var(--aei-fill-b)"}
            style={{ cursor: "pointer" }}
          >
            <title>{name}{members && members.length > 1 ? ` — ${members.join(", ")}` : ""}</title>
          </path>
        );
      })}
    </svg>
  );
}
