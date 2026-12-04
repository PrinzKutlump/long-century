// Load static geometry only when the Pixi Atlas is first mounted.
export async function loadAtlasGeometry() {
  const { default: paths } = await import("./mapGeometry.json");
  return new Map(Object.entries(paths).map(([id, rings]) => [id, rings.map((ring) => {
    const points = [];
    for (let i = 0; i < ring.length; i += 2) points.push([ring[i], ring[i + 1]]);
    return points;
  })]));
}
