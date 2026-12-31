import haramayaLogo from "./1695838293924.jpg";

export default function BrandLogo({ size = 38 }) {
  return (
    <img
      src={haramayaLogo}
      alt="Haramaya University logo"
      width={size}
      height={size}
      style={{
        width: size,
        height: size,
        borderRadius: "50%",
        objectFit: "cover",
        backgroundColor: "#ffffff",
        border: "1.5px solid rgba(229, 184, 75, 0.55)",
        boxShadow: "0 2px 8px rgba(0, 0, 0, 0.18)",
        flexShrink: 0,
        display: "block",
      }}
    />
  );
}
