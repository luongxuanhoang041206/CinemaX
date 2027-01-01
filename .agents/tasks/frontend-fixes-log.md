# CinemaX Frontend Security Fixes Log

## FIX 9 — Admin route guard (High)

**Status: APPLIED**

`apps/fe/src/app/admin/layout.jsx` already existed but had no auth guard — it only delegated to `<Layout>` from `views/admin/Layout.jsx`.

Modified `apps/fe/src/views/admin/Layout.jsx`:
- Added imports: `useRouter` from `next/navigation` and `useAuth` from `../../context/AuthContext`
- Added `useAuth()` destructuring (`user`, `isAdmin`, `loading`) at the top of the `Layout` component
- Added `useEffect` that calls `router.replace("/")` when `!loading && (!user || !isAdmin)`
- Changed the return statement to a ternary: returns `null` when loading/unauthorized, otherwise renders the full admin shell with sidebar/navbar

All existing sidebar logic, keyboard trap, mobile overlay, and `AdminConfirmDialogProvider` are preserved unchanged. The early-return guard is placed in the return expression (not between hooks) to comply with React's Rules of Hooks.

---

## FIX 10 — 401/403 redirect in api.js (High)

**Status: APPLIED (both parts)**

### Part A — `apps/fe/src/lib/api.js`

Added a 401-specific branch inside `request()` before the generic error throw:
- Removes `cinemax.accessToken` from `localStorage`
- Dispatches `new Event("auth:logout")` on `window`
- Throws `"Phiên đăng nhập hết hạn. Vui lòng đăng nhập lại."`

### Part B — `apps/fe/src/context/AuthContext.jsx`

Added a second `useEffect` (after the `checkAuth` effect) that:
- Registers a `handleLogout` listener on `window` for the `auth:logout` event
- `handleLogout` calls `setUser(null)` and redirects to `"/"` via `window.location.href`
- Cleans up the listener on unmount

`setUser` matches the actual state setter name in the file. `window.location.href` is used (not `router.push`) as required.

---

## Build verification

`npm run build` completed successfully — exit code 0, 31 pages generated, no errors or warnings related to the changes.
