import type { TrollViewEntity } from "@/lib/current-user";

type Category = TrollViewEntity["category"];

const paths: Record<Category, React.ReactNode> = {
  troll: (
    <>
      <circle cx="12" cy="11" r="5" />
      <path d="M7 9 L3.5 6.5 L6.5 13" />
      <path d="M17 9 L20.5 6.5 L17.5 13" />
      <path d="M9.5 13.5 q2.5 2 5 0" />
    </>
  ),
  monstre: (
    <>
      <path d="M3 9 q4 -4 9 0 q5 -4 9 0 q-2 6 -9 11 q-7 -5 -9 -11z" />
      <circle cx="9" cy="10" r="0.8" fill="currentColor" />
      <circle cx="15" cy="10" r="0.8" fill="currentColor" />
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

export function CategoryIcon({ category }: { category: Category }) {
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
