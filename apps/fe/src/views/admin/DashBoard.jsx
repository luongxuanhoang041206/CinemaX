"use client";

import { useEffect, useState } from "react";
import { api } from "../../lib/api";

const localDate = () => new Intl.DateTimeFormat("en-CA", {
  timeZone: "Asia/Ho_Chi_Minh", year: "numeric", month: "2-digit", day: "2-digit"
}).format(new Date());
const money = value => Number(value || 0).toLocaleString("vi-VN") + " ₫";

export function DashBoard() {
  const [from, setFrom] = useState(localDate);
  const [to, setTo] = useState(localDate);
  const [data, setData] = useState(null);
  const [audit, setAudit] = useState([]);
  const [error, setError] = useState("");
  useEffect(() => {
    let active = true;
    if (!from || !to || from > to) return;
    api.get(`/api/admin/dashboard?from=${from}&to=${to}`)
      .then(d => { if (active) { setData(d); setError(""); } })
      .catch(e => { if (active) setError(e.message); });
    return () => { active = false; };
  }, [from, to]);
  useEffect(() => {
    api.get("/api/admin/audit-logs?pageSize=20").then(d => setAudit(d.items || [])).catch(() => {});
  }, []);
  return <main className="space-y-6 text-white">
    <h1 className="text-2xl font-bold">Tổng quan doanh thu</h1>
    <div className="flex flex-wrap gap-3">
      <label>Từ ngày <input className="rounded bg-gray-800 p-2" type="date" value={from} onChange={e => setFrom(e.target.value)} /></label>
      <label>Đến ngày <input className="rounded bg-gray-800 p-2" type="date" value={to} onChange={e => setTo(e.target.value)} /></label>
    </div>
    {error && <p className="text-red-400">{error}</p>}
    {data && <>
      <div className="grid gap-3 sm:grid-cols-2">
        <div className="rounded-xl bg-gray-800 p-5">Doanh thu <strong className="block text-2xl">{money(data.revenue)}</strong></div>
        <div className="rounded-xl bg-gray-800 p-5">Vé bán <strong className="block text-2xl">{data.tickets}</strong></div>
      </div>
      {[[ "Theo ngày", data.days, "date" ], [ "Theo phim", data.movies, "name" ], [ "Theo rạp", data.cinemas, "name" ]].map(([title, rows, key]) =>
        <section key={title} className="rounded-xl bg-gray-900 p-4">
          <h2 className="mb-3 font-bold">{title}</h2>
          {rows?.length ? rows.map((r, i) => <p key={i} className="flex justify-between border-t border-white/10 py-2">
            <span>{r[key]}</span><span>{r.tickets} vé · {money(r.revenue)}</span>
          </p>) : <p>Chưa có giao dịch.</p>}
        </section>)}
    </>}
    <section className="rounded-xl bg-gray-900 p-4">
      <h2 className="mb-3 font-bold">Nhật ký gần đây</h2>
      {audit.map(a => <p key={a.id} className="border-t border-white/10 py-2">{a.action} · {a.entityType} · {new Date(a.createdAt).toLocaleString("vi-VN")}</p>)}
    </section>
  </main>;
}
