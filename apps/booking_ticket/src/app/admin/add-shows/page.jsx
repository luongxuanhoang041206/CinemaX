import { redirect } from "next/navigation";

export default function AddShowsRedirectPage() {
  redirect("/admin/shows");
}
