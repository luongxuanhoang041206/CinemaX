"use client";

import { createContext, useContext, useEffect, useState } from "react";
import { api } from "../lib/api";
import toast from "react-hot-toast";

const AuthContext = createContext(null);
const ACCESS_TOKEN_KEY = "cinemax.accessToken";

export function AuthProvider({ children }) {
  const [user, setUser] = useState(null);
  const [loading, setLoading] = useState(true);
  const [isAuthModalOpen, setIsAuthModalOpen] = useState(false);
  const [authModalMode, setAuthModalMode] = useState("login");

  const checkAuth = async () => {
    try {
      const res = await api.get("/api/auth/me");
      setUser(res?.user ?? res ?? null);
    } catch {
      setUser(null);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    checkAuth();
  }, []);

  useEffect(() => {
    const handleLogout = () => {
      setUser(null);
      if (typeof window !== "undefined") {
        window.location.href = "/";
      }
    };
    window.addEventListener("auth:logout", handleLogout);
    return () => window.removeEventListener("auth:logout", handleLogout);
  }, []);

  const openLogin = () => {
    setAuthModalMode("login");
    setIsAuthModalOpen(true);
  };

  const openRegister = () => {
    setAuthModalMode("register");
    setIsAuthModalOpen(true);
  };

  const closeAuthModal = () => {
    setIsAuthModalOpen(false);
  };

  const login = async (email, password) => {
    try {
      const res = await api.post("/api/auth/login", { email, password });
      if (!res?.accessToken || !res?.user) throw new Error("API đăng nhập trả về dữ liệu không hợp lệ.");
      window.localStorage.setItem(ACCESS_TOKEN_KEY, res.accessToken);
      setUser(res.user);
      toast.success("Đăng nhập thành công!");
      closeAuthModal();
      return true;
    } catch (err) {
      toast.error(err.message || "Đăng nhập thất bại.");
      return false;
    }
  };

  const register = async (data) => {
    try {
      const res = await api.post("/api/auth/register", data);
      toast.success("Đăng ký thành công! Mời đăng nhập.");
      setAuthModalMode("login");
      return true;
    } catch (err) {
      toast.error(err.message || "Đăng ký thất bại.");
      return false;
    }
  };

  const logout = async () => {
    try {
      await api.post("/api/auth/logout", {});
      window.localStorage.removeItem(ACCESS_TOKEN_KEY);
      setUser(null);
      toast.success("Đã đăng xuất thành công.");
    } catch {
      window.localStorage.removeItem(ACCESS_TOKEN_KEY);
      setUser(null);
    }
  };

  return (
    <AuthContext.Provider
      value={{
        user,
        loading,
        isAdmin: user?.role === "Admin",
        isAuthModalOpen,
        authModalMode,
        setAuthModalMode,
        openLogin,
        openRegister,
        closeAuthModal,
        login,
        register,
        logout,
        checkAuth,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error("useAuth must be used within an AuthProvider");
  }
  return context;
}
