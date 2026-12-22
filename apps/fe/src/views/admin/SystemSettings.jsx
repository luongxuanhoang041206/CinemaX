"use client";

import { useEffect, useState } from "react";
import toast from "react-hot-toast";
import { api } from "../../lib/api";

const fields = [
  ["cinema.displayName", "Tên hiển thị"],
  ["cinema.supportEmail", "Email hỗ trợ"],
  ["cinema.supportPhone", "Số điện thoại hỗ trợ"]
];

export function SystemSettings() {
  const [values, setValues] = useState({});
  const [busy, setBusy] = useState(false);
  useEffect(() => {
    api.get("/api/admin/system-settings").then(rows =>
      setValues(Object.fromEntries(rows.map(r => [r.key, r.value]))))
      .catch(e => toast.error(e.message));
  }, []);
  async function save(e) {
    e.preventDefault();
    setBusy(true);
    try {
      for (const [key, label] of fields) {
        if (values[key]?.trim()) await api.put(`/api/admin/system-settings/${key}`, { value: values[key], description: label });
      }
      toast.success("Đã lưu cấu hình.");
    } catch (err) { toast.error(err.message); }
    finally { setBusy(false); }
  }
  return <form onSubmit={save} className="max-w-xl space-y-4 text-white">
    <h1 className="text-2xl font-bold">Cấu hình rạp</h1>
    {fields.map(([key, label]) => <label key={key} className="block">{label}
      <input className="mt-1 w-full rounded bg-gray-800 p-3" value={values[key] || ""}
        onChange={e => setValues(old => ({ ...old, [key]: e.target.value }))} />
    </label>)}
    <button disabled={busy} className="rounded bg-primary px-5 py-2 text-black">Lưu</button>
  </form>;
}
