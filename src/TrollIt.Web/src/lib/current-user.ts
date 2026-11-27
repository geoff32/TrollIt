import { cookies } from "next/headers";

export interface AuthenticatedUser {
  id: string;
  email: string;
  displayName: string;
}

export async function getCurrentUser(): Promise<AuthenticatedUser | null> {
  const cookieHeader = (await cookies()).toString();
  const response = await fetch(
    `${process.env.TROLLIT_API_URL ?? "http://localhost:5093"}/api/auth/me`,
    {
      headers: { cookie: cookieHeader },
      cache: "no-store",
    },
  );
  if (response.status === 401) return null;
  if (!response.ok) {
    throw new Error(`Impossible de vérifier la session (HTTP ${response.status}).`);
  }
  return (await response.json()) as AuthenticatedUser;
}
