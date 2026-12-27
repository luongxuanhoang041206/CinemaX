import { api } from "./api";
import { addDays } from "./revenuePeriods";

export function revenueQueryString(selection) {
  const { period, year, month, quarter, weekStart } = selection;
  return new URLSearchParams({ period, year, month, quarter, weekStart }).toString();
}

export async function getRevenueReport(queryString, options) {
  const q = new URLSearchParams(queryString);
  const period = q.get("period");
  const year = Number(q.get("year"));
  const month = Number(q.get("month"));
  const quarter = Number(q.get("quarter"));
  const iso = (y, m) => {
    const d = new Date(Date.UTC(y, m - 1, 1));
    return d.toISOString().slice(0, 10);
  };
  const startDate = period === "week" ? q.get("weekStart")
    : period === "month" ? iso(year, month)
    : period === "quarter" ? iso(year, (quarter - 1) * 3 + 1) : iso(year, 1);
  const endDate = period === "week" ? addDays(startDate, 7)
    : period === "month" ? iso(year, month + 1)
    : period === "quarter" ? iso(year, quarter * 3 + 1) : iso(year + 1, 1);
  const data = await api.get(`/api/admin/dashboard?from=${startDate}&to=${addDays(endDate, -1)}`, options);
  const byDate = new Map(data.days.map(d => [d.date, d.revenue]));
  const revenueTrend = [];
  if (period === "quarter" || period === "year") {
    for (let date = startDate; date < endDate;) {
      const prefix = date.slice(0, 7);
      const revenue = data.days.filter(d => d.date.startsWith(prefix)).reduce((sum, d) => sum + d.revenue, 0);
      revenueTrend.push({ date, label: `T${Number(prefix.slice(5))}`, revenue });
      const next = new Date(`${date}T00:00:00Z`);
      next.setUTCMonth(next.getUTCMonth() + 1);
      date = next.toISOString().slice(0, 10);
    }
  } else {
    for (let date = startDate; date < endDate; date = addDays(date, 1))
      revenueTrend.push({ date, revenue: byDate.get(date) ?? 0 });
  }
  return {
    startDate, endDate, totalRevenue: data.revenue, totalConfirmedBookings: data.bookings,
    avgTicketValue: data.bookings ? data.revenue / data.bookings : 0,
    revenueTrend,
    topMovies: [...data.movies].sort((a, b) => b.revenue - a.revenue).slice(0, 5)
      .map(m => ({ movieTitle: m.name, revenue: m.revenue })),
    cinemaRevenue: data.cinemas.map(c => ({ cinemaName: c.name, revenue: c.revenue }))
  };
}
