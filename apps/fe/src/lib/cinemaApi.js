import { api } from "./api";

export function normalizeCinema(cinema) {
  if (!cinema) return cinema;
  return {
    ...cinema,
    id: cinema.cinemaId ?? cinema.id,
    status: cinema.status ?? (cinema.isActive === undefined ? undefined : cinema.isActive ? "Active" : "Inactive"),
  };
}

export function getAdminCinemas(filters = {}) {
  const query = new URLSearchParams();

  if (filters.city && String(filters.city).trim()) {
    query.set("city", String(filters.city).trim());
  }
  const search = filters.search ?? filters.keyword;
  if (search && String(search).trim()) {
    query.set("search", String(search).trim());
  }
  if (filters.isActive !== undefined && filters.isActive !== null && String(filters.isActive).trim() !== "") {
    query.set("isActive", String(filters.isActive));
  } else if (filters.status && String(filters.status).trim()) {
    const s = String(filters.status).trim().toLowerCase();
    if (s === "active" || s === "true") query.set("isActive", "true");
    else if (s === "inactive" || s === "false") query.set("isActive", "false");
  }
  if (filters.page !== undefined && filters.page !== null) {
    query.set("page", String(filters.page));
  }
  if (filters.pageSize !== undefined && filters.pageSize !== null) {
    query.set("pageSize", String(filters.pageSize));
  }

  const queryString = query.toString();
  return api.get(`/api/admin/cinemas${queryString ? `?${queryString}` : ""}`);
}

export function getAdminCinemaRecords(response) {
  const raw = Array.isArray(response?.items)
    ? response.items
    : Array.isArray(response?.data)
      ? response.data
      : Array.isArray(response)
        ? response
        : [];
  return raw.map(normalizeCinema);
}

export function getAdminCinemaDetail(id) {
  return api.get(`/api/admin/cinemas/${id}`).then(normalizeCinema);
}
