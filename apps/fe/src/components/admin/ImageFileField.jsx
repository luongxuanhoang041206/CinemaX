"use client";

export function ImageFileField({ label, value, onChange, className = "" }) {
  return <div className={className}>
    <label className="text-sm text-gray-300">
      {label}
      <input type="text" value={value || ""} onChange={e => onChange(e.target.value)}
        placeholder="https://..." className="mt-2 w-full rounded-lg border border-gray-700 bg-black/40 px-3 py-2 text-white" />
    </label>
    {value && <img src={value} alt="" className="mt-2 h-24 w-16 rounded-lg bg-gray-800 object-cover" />}
  </div>;
}
