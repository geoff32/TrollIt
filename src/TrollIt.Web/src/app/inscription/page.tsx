import Link from "next/link";
import AuthForm from "@/components/auth-form";

export default async function RegisterPage({
  searchParams,
}: Readonly<{
  searchParams: Promise<{ returnTo?: string }>;
}>) {
  const { returnTo } = await searchParams;
  const redirectTo =
    returnTo?.startsWith("/groups/invitation?code=") ? returnTo : "/";

  return (
    <main className="auth-layout">
      <section className="auth-aside">
        <Link className="brand" href="/">
          <img className="brand-icon" src="/icon.svg" alt="" width={34} height={34} />
          <span>Troll<span className="brand-light">It</span></span>
        </Link>
        <div className="aside-copy">
          <span className="eyebrow">VOTRE PROCHAINE AVENTURE</span>
          <h1>Le Hall est plus grand ensemble.</h1>
          <p>Créez votre espace tactique et préparez-vous à écrire la suite de votre légende.</p>
        </div>
        <div className="aside-footer"><span className="status-dot" /> Un nouvel aventurier est toujours le bienvenu</div>
      </section>
      <section className="auth-main">
        <div className="auth-card">
          <span className="eyebrow">NOUVEAU DANS LE HALL ?</span>
          <h2>Poser son baluchon</h2>
          <p className="muted">Créez votre accès TrollIt avec votre numéro de troll et vos mots de passe.</p>
          <AuthForm mode="register" redirectTo={redirectTo} />
          <p className="auth-switch">Déjà membre ? <Link href={redirectTo === "/" ? "/connexion" : `/connexion?returnTo=${encodeURIComponent(redirectTo)}`}>Se connecter</Link></p>
          <p className="legal-note">TrollIt est un outil communautaire indépendant, non affilié à MountyHall.</p>
        </div>
      </section>
    </main>
  );
}
