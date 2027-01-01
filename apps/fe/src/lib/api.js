// React is hosted by ASP.NET in production, so API requests use the same origin.
const API_BASE = "";
const ACCESS_TOKEN_KEY = "cinemax.accessToken";

export class ApiUnavailableError extends Error {
  constructor(path) {
    super(`Chức năng này chưa có API: ${path}`);
    this.name = "ApiUnavailableError";
    this.path = path;
  }
}

const unavailableApiPatterns = [
  /^\/api\/movies\/\d+\/(cinemas|showtimes)(\/|$)/,
  /^\/api\/payment(\/|$)/,
];

function normalizedPath(path) {
  const url = new URL(path, typeof window === "undefined" ? "http://localhost" : window.location.origin);
  return url.pathname;
}

function ensureApiExists(path) {
  const pathname = normalizedPath(path);
  if (unavailableApiPatterns.some((pattern) => pattern.test(pathname))) {
    throw new ApiUnavailableError(pathname);
  }
}

export const api = {
  baseUrl: API_BASE,

  async request(path, options = {}) {
    ensureApiExists(path);
    const url = path.startsWith("http") ? path : `${API_BASE}${path}`;
    const isFormData = typeof FormData !== "undefined" && options.body instanceof FormData;
    const headers = {
      ...(!isFormData ? { "Content-Type": "application/json" } : {}),
      ...(options.headers || {}),
    };
    const token = typeof window !== "undefined" ? window.localStorage.getItem(ACCESS_TOKEN_KEY) : null;
    if (token && !headers.Authorization && !headers.authorization) {
      headers.Authorization = `Bearer ${token}`;
    }

    const config = {
      ...options,
      headers,
      credentials: "include", // Cần thiết để gửi và nhận Session Cookie
    };

    try {
      const response = await fetch(url, config);
      const data = await response.json().catch(() => null);

      if (!response.ok) {
        if (response.status === 401) {
          if (typeof window !== "undefined") {
            const requestPath = normalizedPath(path);
            if (requestPath !== "/api/auth/login") {
              window.localStorage.removeItem("cinemax.accessToken");
              window.dispatchEvent(new Event("auth:logout"));
            }
          }
          throw new Error("Phiên đăng nhập hết hạn. Vui lòng đăng nhập lại.");
        }
        const validationErrors = data?.errors && Object.values(data.errors).flat().filter(Boolean).join(" ");
        const errorMessage = data?.message || validationErrors || data?.title || `Lỗi yêu cầu: ${response.status} ${response.statusText}`;
        throw new Error(errorMessage);
      }

      return data;
    } catch (error) {
      console.error(`API Error [${options.method || "GET"} ${path}]:`, error);
      throw error;
    }
  },

  get(path, options = {}) {
    return this.request(path, { ...options, method: "GET" });
  },

  post(path, body) {
    return this.request(path, {
      method: "POST",
      body: typeof FormData !== "undefined" && body instanceof FormData ? body : JSON.stringify(body),
    });
  },

  put(path, body) {
    return this.request(path, {
      method: "PUT",
      body: typeof FormData !== "undefined" && body instanceof FormData ? body : JSON.stringify(body),
    });
  },

  patch(path, body) {
    return this.request(path, {
      method: "PATCH",
      body: JSON.stringify(body),
    });
  },

  delete(path) {
    return this.request(path, { method: "DELETE" });
  },

  async upload(path, formData, options = {}) {
    ensureApiExists(path);
    const url = path.startsWith("http") ? path : `${API_BASE}${path}`;
    const token = typeof window !== "undefined" ? window.localStorage.getItem(ACCESS_TOKEN_KEY) : null;
    const response = await fetch(url, {
      method: "POST",
      credentials: "include",
      headers: token ? { Authorization: `Bearer ${token}` } : {},
      body: formData,
      signal: options.signal,
    });
    const data = await response.json().catch(() => null);
    if (!response.ok) {
      throw new Error(data?.message || "Không tải được ảnh lên.");
    }
    return data;
  },
};
