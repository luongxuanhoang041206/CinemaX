import { api } from "./api";
import { getAdminCinemas } from "./cinemaApi";
import { addDays } from "./revenuePeriods";

function unwrapPage(response) {
  return Array.isArray(response) ? response : response?.items ?? response?.data ?? [];
}

function normalizeShowtime(item) {
  return {
    ...item,
    id: item.showtimeId ?? item.id,
    movieName: item.movieTitle ?? item.movieName,
    price: item.basePrice ?? item.price,
  };
}

function queryString(values) {
  const query = new URLSearchParams();
  const supported = {
    movieId: values.movieId,
    cinemaId: values.cinemaId,
    roomId: values.roomId,
    date: values.date ?? values.showDate,
    status: values.status,
    page: values.page,
    pageSize: values.pageSize,
  };
  Object.entries(supported).forEach(([key, value]) => {
    if (value !== undefined && value !== null && String(value).trim() !== "") query.set(key, String(value).trim());
  });
  return query.toString();
}

export async function getAdminShowtimes(filters = {}) {
  const query = queryString(filters);
  const response = await api.get(`/api/admin/showtimes${query ? `?${query}` : ""}`);
  let items = unwrapPage(response).map(normalizeShowtime);
  const keyword = String(filters.keyword || "").trim().toLowerCase();
  const filtered = keyword
    ? items.filter((item) => `${item.movieName} ${item.cinemaName} ${item.roomName}`.toLowerCase().includes(keyword))
    : items;
  items = [...filtered].sort((a, b) => {
    const key = filters.sortBy === "price" ? "price" : filters.sortBy;
    const left = a[key] ?? "";
    const right = b[key] ?? "";
    const comparison = left > right ? 1 : left < right ? -1 : 0;
    return comparison * (filters.sortOrder === "asc" ? 1 : -1);
  });
  return {
    data: items,
    totalItems: keyword ? items.length : response?.total ?? response?.totalItems ?? items.length,
    totalPages: keyword ? 1 : Math.ceil((response?.total ?? response?.totalItems ?? items.length) / (response?.pageSize ?? filters.pageSize ?? 20)),
    currentPage: response?.page ?? response?.currentPage ?? filters.page ?? 1,
  };
}

export async function getShowtimeCalendar(filters) {
  const { startDate, endDate } = filters;
  const [catalogs, days] = await Promise.all([
    getShowtimeCatalogs(),
    (async () => {
      const results = [];
      for (let date = startDate; date <= endDate; date = addDays(date, 1)) {
        let page = 1;
        while (true) {
          const result = await getAdminShowtimes({ ...filters, date, page, pageSize: 100 });
          results.push(...result.data);
          if (page >= result.totalPages) break;
          page++;
        }
      }
      return results;
    })()
  ]);
  return { data: catalogs.cinemas
    .filter(c => !filters.cinemaId || String(c.id) === String(filters.cinemaId))
    .map(c => ({ ...c, rooms: catalogs.rooms
      .filter(r => String(r.cinemaId) === String(c.id) && (!filters.roomId || String(r.id) === String(filters.roomId)))
      .map(r => ({ ...r, showtimes: days.filter(s => String(s.roomId) === String(r.id))
        .map(s => ({ ...s, cinemaName: c.name })) })) })) };
}

export async function getAdminShowtime(id) {
  return normalizeShowtime(await api.get(`/api/admin/showtimes/${id}`));
}

export function createShowtime(payload) {
  return api.post("/api/admin/showtimes", {
    movieId: Number(payload.movieId),
    roomId: Number(payload.roomId),
    showDate: payload.showDate ?? payload.date,
    startTime: payload.startTime,
    basePrice: Number(payload.basePrice ?? payload.price),
    vipMultiplier: Number(payload.vipMultiplier),
  });
}

export function updateShowtime(id, payload) {
  return api.put(`/api/admin/showtimes/${id}`, {
    movieId: Number(payload.movieId),
    roomId: Number(payload.roomId),
    showDate: payload.showDate ?? payload.date,
    startTime: payload.startTime,
    basePrice: Number(payload.basePrice ?? payload.price),
    vipMultiplier: Number(payload.vipMultiplier),
  });
}

export function cancelShowtime(id) {
  return api.patch(`/api/admin/showtimes/${id}/cancel`);
}

export function completeShowtime(id) {
  return api.patch(`/api/admin/showtimes/${id}/complete`);
}

export async function getShowtimeCatalogs() {
  const [firstCinemaPage, roomsResponse] = await Promise.all([
    getAdminCinemas({ page: 1, pageSize: 100 }),
    api.get("/api/admin/rooms"),
  ]);

  const cinemas = unwrapPage(firstCinemaPage);
  const total = Number(firstCinemaPage?.total ?? firstCinemaPage?.totalItems ?? cinemas.length);
  const pageSize = Number(firstCinemaPage?.pageSize ?? 100);
  const totalPages = Math.ceil(total / pageSize);
  for (let page = 2; page <= totalPages; page += 1) {
    cinemas.push(...unwrapPage(await getAdminCinemas({ page, pageSize })));
  }

  const movies = [];
  for (let page = 1; page <= 100; page += 1) {
    const response = await api.get(`/api/admin/movies?page=${page}&pageSize=100`);
    const items = unwrapPage(response);
    movies.push(...items.map((movie) => ({
      ...movie,
      id: movie.movieId ?? movie.id,
      duration: movie.durationMinutes ?? movie.duration,
    })));
    if (movies.length >= Number(response?.total ?? Infinity) || items.length === 0) break;
  }

  return {
    cinemas: cinemas.map((cinema) => ({ ...cinema, id: cinema.cinemaId ?? cinema.id })),
    rooms: unwrapPage(roomsResponse).map((room) => ({ ...room, id: room.roomId ?? room.id })),
    movies,
  };
}
