"use client";

import NextLink from "next/link";
import {
  useParams as useNextParams,
  usePathname,
  useRouter,
  useSearchParams as useNextSearchParams,
} from "next/navigation";
import { useCallback, useMemo } from "react";

const STATE_STORAGE_PREFIX = "__cinemax_nav_state__:";

function saveNavigationState(href, state) {
  if (typeof window === "undefined" || state === undefined) return;
  try {
    const url = new URL(href, window.location.origin);
    window.sessionStorage.setItem(`${STATE_STORAGE_PREFIX}${url.pathname}`, JSON.stringify(state));
  } catch {
    // ignore storage quota errors
  }
}

function readNavigationState(pathname) {
  if (typeof window === "undefined" || !pathname) return null;
  try {
    const raw = window.sessionStorage.getItem(`${STATE_STORAGE_PREFIX}${pathname}`);
    return raw ? JSON.parse(raw) : null;
  } catch {
    return null;
  }
}

export function Link({ to, href, state, ...rest }) {
  const target = href ?? to ?? "#";
  return (
    <NextLink
      href={target}
      onClick={(e) => {
        if (state !== undefined && typeof target === "string") {
          saveNavigationState(target, state);
        }
        rest.onClick?.(e);
      }}
      {...rest}
    />
  );
}

export function NavLink({ to, href, end = false, className, children, ...rest }) {
  const pathname = usePathname() || "/";
  const target = String(href ?? to ?? "/");
  const isActive = end ? pathname === target : pathname === target || pathname.startsWith(`${target}/`);
  const resolvedClassName = typeof className === "function" ? className({ isActive }) : className;

  return (
    <NextLink href={target} className={resolvedClassName} {...rest}>
      {typeof children === "function" ? children({ isActive }) : children}
    </NextLink>
  );
}

export function useNavigate() {
  const router = useRouter();
  return useCallback(
    (to, options = {}) => {
      if (typeof to === "number") {
        if (to < 0) router.back();
        else router.forward();
        return;
      }
      if (options?.state !== undefined) {
        saveNavigationState(to, options.state);
      }
      if (options?.replace) {
        router.replace(to);
      } else {
        router.push(to);
      }
    },
    [router],
  );
}

export function useLocation() {
  const pathname = usePathname() || "/";
  const searchParams = useNextSearchParams();
  const searchString = searchParams?.toString() || "";
  const search = searchString ? `?${searchString}` : "";
  const state = useMemo(() => readNavigationState(pathname), [pathname]);

  return { pathname, search, hash: "", state };
}

export function useParams() {
  return useNextParams();
}

export function useSearchParams() {
  const searchParams = useNextSearchParams();
  const pathname = usePathname() || "/";
  const router = useRouter();

  const setSearchParams = useCallback(
    (nextInit, options = {}) => {
      const current = new URLSearchParams(searchParams?.toString() || "");
      const resolved = typeof nextInit === "function" ? nextInit(current) : new URLSearchParams(nextInit);
      const query = resolved.toString();
      const url = query ? `${pathname}?${query}` : pathname;
      if (options?.replace === false) {
        router.push(url);
      } else {
        router.replace(url);
      }
    },
    [pathname, router, searchParams],
  );

  return [searchParams, setSearchParams];
}
