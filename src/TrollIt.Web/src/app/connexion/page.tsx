import Link from "next/link";
import AuthForm from "@/components/auth-form";

export default async function LoginPage({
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
          <span className="eyebrow">LE REGARD TACTIQUE</span>
          <h1>Le Hall n’attend pas.</h1>
          <p>Gardez une longueur d’avance. Retrouvez vos repères, vos compagnons et vos prochains objectifs au même endroit.</p>
        </div>
        <div className="aside-footer"><span className="status-dot" /> Les Terres sont en effervescence</div>
      </section>
      <section className="auth-main">
        <div className="auth-card">
          <span className="eyebrow">BON RETOUR, TROLL</span>
          <h2>Reprendre la piste</h2>
          <p className="muted">Connectez-vous avec votre numéro de troll et votre mot de passe TrollIt.</p>
          <p className="migration-banner">
            <span>Notre outil vient d’évoluer vers une nouvelle version.</span>
            <span>Le mode de connexion a changé : nous vous invitons à suivre la procédure.</span>
            <Link href="/migration">Consulter la procédure de connexion <span aria-hidden="true">↗</span></Link>
          </p>
          <AuthForm mode="login" redirectTo={redirectTo} />
          <p className="auth-switch"><Link href="/mot-de-passe-oublie">Mot de passe oublié ?</Link></p>
          <p className="auth-switch">Pas encore de compte ? <Link href={redirectTo === "/" ? "/inscription" : `/inscription?returnTo=${encodeURIComponent(redirectTo)}`}>Créer mon compte</Link></p>
          <p className="legal-note">TrollIt est un outil communautaire indépendant, non affilié à MountyHall.</p>
        </div>
      </section>
    </main>
  );
}
