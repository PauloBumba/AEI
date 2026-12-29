interface LogoProps {
  size?: number;
  className?: string;
}

/**
 * Símbolo do AEI (admin) — tile arredondado com o gradiente dourado da
 * marca do portal + monograma "AEI". Mesmo enquadramento (64×64, rx=16)
 * do logo da referência para o sidebar/topbar encaixarem sem ajuste.
 */
export function Logo({ size = 32, className = "" }: LogoProps) {
  return (
    <svg
      viewBox="0 0 64 64"
      width={size}
      height={size}
      className={className}
      role="img"
      aria-label="Logo do AEI"
    >
      <defs>
        <linearGradient id="aeiLogoGrad" x1="0%" y1="0%" x2="100%" y2="100%">
          <stop offset="0%" style={{ stopColor: "#e8b93e", stopOpacity: 1 }} />
          <stop offset="100%" style={{ stopColor: "#b8860b", stopOpacity: 1 }} />
        </linearGradient>
      </defs>

      <rect x="2" y="2" width="60" height="60" rx="16" fill="url(#aeiLogoGrad)" />

      {/* Monograma AEI */}
      <text
        x="32"
        y="41"
        textAnchor="middle"
        fontFamily="Inter, system-ui, sans-serif"
        fontSize="24"
        fontWeight="800"
        letterSpacing="1"
        fill="#1a1405"
      >
        AEI
      </text>

      {/* Filete inferior — acento da marca */}
      <rect x="16" y="48" width="32" height="3" rx="1.5" fill="#1a1405" opacity="0.55" />
    </svg>
  );
}
