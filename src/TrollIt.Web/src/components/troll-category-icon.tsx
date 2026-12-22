import type { TrollViewEntity } from "@/lib/current-user";

type Category = TrollViewEntity["category"];

const paths: Record<Category, React.ReactNode> = {
  troll: (
    <>
      <circle cx="12" cy="11.5" r="6.5" />
      <path d="M6 9 L1.5 5.5 L5.5 14" />
      <path d="M18 9 L22.5 5.5 L18.5 14" />
      <path d="M8.5 15 q3.5 3 7 0" />
    </>
  ),
  monstre: (
    <>
      <path d="M4 13 V8 a8 8 0 0 1 16 0 v5 z" />
      <path d="M8 13 v4.5 h8 v-4.5" />
      <circle cx="9" cy="9.5" r="1.4" fill="currentColor" />
      <circle cx="15" cy="9.5" r="1.4" fill="currentColor" />
    </>
  ),
  tresor: (
    <>
      <path d="M6 4 h12 l3 5 -9 11 -9 -11z" />
      <path d="M3 9 h18" />
      <path d="M9 9 l3 11 3 -11" />
    </>
  ),
  lieu: (
    <>
      <path d="M4 21 V10 h3 V6 h2 V4 h2 v2 h2 v4 h3 v11 z" />
      <path d="M10 21 v-5 h4 v5" />
    </>
  ),
  champignon: (
    <>
      <path d="M3.5 12 a8.5 7 0 0 1 17 0 z" />
      <path d="M9 12 v7 h6 v-7" />
    </>
  ),
};

export function CategoryIcon({ category }: Readonly<{ category: Category }>) {
  return (
    <svg
      className={`troll-category-icon troll-category-icon--${category}`}
      viewBox="0 0 24 24"
      width="1em"
      height="1em"
      fill="none"
      stroke="currentColor"
      strokeWidth="2"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
      focusable="false"
    >
      {paths[category]}
    </svg>
  );
}
