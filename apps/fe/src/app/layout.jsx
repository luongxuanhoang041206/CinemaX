import "../index.css";
import { ClientShell } from "./ClientShell";

export const metadata = {
  title: "booking_ticket",
  description: "CinemaX Booking Ticket",
  icons: {
    icon: "/favicon.svg",
  },
};

export default function RootLayout({ children }) {
  return (
    <html lang="vi" className="scroll-smooth">
      <body>
        <ClientShell>{children}</ClientShell>
      </body>
    </html>
  );
}
