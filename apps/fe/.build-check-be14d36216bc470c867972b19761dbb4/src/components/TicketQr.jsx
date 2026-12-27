"use client";

import { useMemo } from "react";
import { BarcodeFormat, QRCodeWriter } from "@zxing/library";

export function TicketQr({ value }) {
  const qr = useMemo(() => {
    if (!value) return null;
    const matrix = new QRCodeWriter().encode(value, BarcodeFormat.QR_CODE, 0, 0, new Map());
    const size = matrix.getWidth();
    let path = "";
    for (let y = 0; y < size; y++) {
      for (let x = 0; x < size; x++) {
        if (matrix.get(x, y)) path += `M${x} ${y}h1v1h-1z`;
      }
    }
    return { size, path };
  }, [value]);
  if (!qr) return null;
  return <svg role="img" aria-label="QR vé" viewBox={`0 0 ${qr.size} ${qr.size}`}
    className="h-48 w-48 rounded bg-white" shapeRendering="crispEdges">
    <rect width={qr.size} height={qr.size} fill="white" />
    <path d={qr.path} fill="black" />
  </svg>;
}
