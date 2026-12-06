export interface OrderOverviewDTO {
  queued: number;
  metrics: { placedAt: string; total: number; units: number }[];
}
