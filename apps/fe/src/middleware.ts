import { NextRequest, NextResponse } from "next/server";

// Indicator cookie set by AuthContext on login and cleared on logout.
// It carries no sensitive data — the real JWT stays in localStorage.
// The middleware blocks obvious unauthenticated navigations before the
// client-side guard in views/admin/Layout.jsx fires.
const AUTH_INDICATOR_COOKIE = "cinemax.isLoggedIn";

export function middleware(request: NextRequest) {
  const isLoggedIn = request.cookies.get(AUTH_INDICATOR_COOKIE)?.value === "1";

  if (!isLoggedIn) {
    const homeUrl = request.nextUrl.clone();
    homeUrl.pathname = "/";
    homeUrl.searchParams.set("redirect", request.nextUrl.pathname);
    return NextResponse.redirect(homeUrl);
  }

  return NextResponse.next();
}

export const config = {
  matcher: ["/admin/:path*"],
};
