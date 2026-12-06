export async function readJson<T>(response: Response, fallback: T): Promise<T> {
  const text = await response.text();
  return text ? (JSON.parse(text) as T) : fallback;
}
