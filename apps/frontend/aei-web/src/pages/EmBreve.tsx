import { L, cardL, microL, pageLight, wrap } from "../theme";

export default function EmBreve({ area }: { area: string }) {
  return (
    <main style={pageLight}><div style={wrap}>
      <div style={cardL}>
        <div style={microL}>{area}</div>
        <h1 style={{ fontSize: "1.2rem", margin: "0.5rem 0" }}>Em construção</h1>
        <p style={{ color: L.muted, fontSize: "0.85rem", lineHeight: 1.7 }}>
          Esta área faz parte do portal AEI e está no roadmap. Será alimentada pelas
          entidades já modeladas (candidatos, partidos, documentos, acontecimentos,
          territórios) à medida que a ingestão avança — sempre com fonte e metodologia.
        </p>
      </div>
    </div></main>
  );
}
