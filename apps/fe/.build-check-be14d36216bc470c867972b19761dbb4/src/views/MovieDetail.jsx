"use client";

import { useEffect, useState } from "react";
import { useNavigate, useParams } from "../lib/router";
import { BlurCicle } from "../components/BlurCircle";
import { Heart, PlayCircleIcon, ClockIcon, CalendarIcon, XIcon } from "lucide-react";
import timeFormat from "../lib/timeFormat";
import { DateSelect } from "../components/DateSelect";
import { Loading } from "../components/Loading";
import { api } from "../lib/api";
import toast from "react-hot-toast";
import { useTranslation } from "react-i18next";

export function MovieDetails() {
  const { id } = useParams();
  const [movie, setMovie] = useState(null);
  const [loading, setLoading] = useState(true);
  const [movieLoadError, setMovieLoadError] = useState("");
  const [isTrailerOpen, setIsTrailerOpen] = useState(false);
  const navigate = useNavigate();
  const { t } = useTranslation();

  useEffect(() => {
    const fetchMovieData = async () => {
      setLoading(true);
      try {
        setMovieLoadError("");
        setMovie(await api.get(`/api/movies/${id}`));
      } catch (error) {
        setMovieLoadError(error.message || "Không tải được thông tin phim.");
      } finally {
        setLoading(false);
      }
    };

    fetchMovieData();
  }, [id]);

  if (loading) return <Loading />;
  if (!movie) {
    return (
      <div className="flex flex-col items-center justify-center h-[70vh] text-center">
        <h2 className="text-2xl font-bold text-white mb-4">{movieLoadError || t("movieDetail.notFoundTitle")}</h2>
        <button
          onClick={() => navigate("/movies")}
          className="px-6 py-2 bg-primary text-white rounded-full font-medium"
        >
          {t("movieDetail.backToMovies")}
        </button>
      </div>
    );
  }

  const poster = movie.posterUrl || movie.poster_path || "https://images.unsplash.com/photo-1489599849927-2ee91cede3ba?w=800";
  const duration = movie.durationMinutes || movie.duration || movie.runtime || 120;
  const genresStr = Array.isArray(movie.genres)
    ? movie.genres.map((g) => (typeof g === "string" ? g : g.name)).join(", ")
    : t("movieDetail.fallbackGenres");
  const releaseYear = movie.releaseDate
    ? new Date(movie.releaseDate).getFullYear()
    : "2025";
  const trailerUrl = movie.trailerUrl || "https://www.youtube.com/watch?v=WpW36ldAqnM";

  return (
    <div className="px-6 md:px-16 lg:px-40 pt-32 md:pt-40 min-h-screen">
      {/* Trailer Modal */}
      {isTrailerOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/90 backdrop-blur-md">
          <div className="relative w-full max-w-4xl bg-gray-900 rounded-2xl overflow-hidden border border-primary/40 shadow-2xl">
            <button
              onClick={() => setIsTrailerOpen(false)}
              className="absolute top-4 right-4 z-10 text-white bg-black/60 p-2 rounded-full hover:bg-primary transition cursor-pointer"
            >
              <XIcon className="w-6 h-6" />
            </button>
            <div className="aspect-video w-full">
              <iframe
                src={trailerUrl.replace("watch?v=", "embed/") + "?autoplay=1"}
                title={movie.title}
                className="w-full h-full"
                allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture"
                allowFullScreen
              />
            </div>
          </div>
        </div>
      )}

      {/* Movie Details Hero */}
      <div className="flex flex-col md:flex-row gap-10 max-w-6xl mx-auto">
        <div className="shrink-0 max-md:mx-auto">
          <img
            src={poster}
            alt={movie.title}
            className="rounded-2xl h-110 w-76 object-cover shadow-2xl shadow-primary/20 border border-white/10"
            onError={(e) => {
              e.target.src = "https://images.unsplash.com/photo-1489599849927-2ee91cede3ba?w=800";
            }}
          />
        </div>

        <div className="relative flex flex-col justify-center gap-4">
          <BlurCicle top="-100px" left="-100px" />
          <span className="text-primary text-xs tracking-widest font-bold uppercase">
            {t("movieDetail.nowShowingBadge")}
          </span>

          <h1 className="text-3xl md:text-5xl font-bold text-white leading-tight">
            {movie.title}
          </h1>

          <div className="flex items-center gap-4 text-gray-300 text-sm">
            <span className="flex items-center gap-1">
              <ClockIcon className="w-4 h-4 text-gray-400" />
              {timeFormat(duration)}
            </span>
            <span>&bull;</span>
            <span className="flex items-center gap-1">
              <CalendarIcon className="w-4 h-4 text-gray-400" />
              {releaseYear}
            </span>
          </div>

          <p className="text-gray-300 text-sm leading-relaxed max-w-xl">
            {movie.description || movie.overview || t("movieDetail.fallbackDescription")}
          </p>

          <div className="text-sm text-gray-400 space-y-1">
            <p><strong className="text-gray-200">{t("movieDetail.genre")}</strong> {genresStr}</p>
            {movie.director && <p><strong className="text-gray-200">{t("movieDetail.director")}</strong> {movie.director}</p>}
            {movie.actors && <p><strong className="text-gray-200">{t("movieDetail.cast")}</strong> {movie.actors}</p>}
            {movie.language && <p><strong className="text-gray-200">{t("movieDetail.language")}</strong> {movie.language}</p>}
          </div>

          <div className="flex items-center flex-wrap gap-4 mt-4">
            <button
              onClick={() => setIsTrailerOpen(true)}
              className="flex items-center gap-2 px-6 py-3 text-sm bg-gray-800 hover:bg-gray-700 text-white transition rounded-xl font-medium cursor-pointer active:scale-95 border border-white/10"
            >
              <PlayCircleIcon className="w-5 h-5 text-primary" />
              {t("movieDetail.watchTrailer")}
            </button>
            <a
              href="#dateSelect"
              className="px-8 py-3 text-sm bg-primary hover:bg-primary-dull text-white transition rounded-xl font-semibold cursor-pointer shadow-lg shadow-primary/30 active:scale-95"
            >
              {t("movieDetail.bookNow")}
            </a>
            <button
              onClick={() => toast.success(t("movieDetail.addedToFavorites"))}
              className="bg-gray-800/80 hover:bg-gray-700 p-3 rounded-xl transition cursor-pointer text-gray-400 hover:text-red-500 border border-white/10"
            >
              <Heart className="w-5 h-5" />
            </button>
          </div>
        </div>
      </div>

      {/* Date & Showtime Selector */}
      <DateSelect
        id={id}
      />

      {/* Similar Movies */}
      <div className="my-24">
        <p className="text-2xl font-bold text-white mb-8">{t("movieDetail.similarMovies")}</p>
        <div className="flex flex-wrap max-sm:justify-center gap-8">
          <p className="text-sm text-gray-500">API gợi ý phim tương tự chưa có.</p>
        </div>
      </div>
    </div>
  );
}
