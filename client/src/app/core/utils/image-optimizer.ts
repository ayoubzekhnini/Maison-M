/**
 * Réduit une image AVANT l'envoi : côté max 1600 px, format WebP.
 * Une photo de téléphone de 5 Mo devient ~150 Ko : upload plus rapide, pages plus légères pour les visiteurs.
 * Si quelque chose échoue (navigateur ancien, fichier étrange), le fichier d'origine est conservé tel quel.
 */
export async function optimizeImage(file: File, maxSide = 1600, quality = 0.85): Promise<File> {
  try {
    const bitmap = await createImageBitmap(file); // applique l'orientation EXIF
    const scale = Math.min(1, maxSide / Math.max(bitmap.width, bitmap.height));
    const width = Math.max(1, Math.round(bitmap.width * scale));
    const height = Math.max(1, Math.round(bitmap.height * scale));

    const canvas = document.createElement('canvas');
    canvas.width = width;
    canvas.height = height;
    const context = canvas.getContext('2d');
    if (!context) {
      bitmap.close();
      return file;
    }
    context.drawImage(bitmap, 0, 0, width, height);
    bitmap.close();

    const blob = await new Promise<Blob | null>(resolve => canvas.toBlob(resolve, 'image/webp', quality));
    // On ne garde la version recompressée que si elle est réellement plus légère
    if (!blob || blob.type !== 'image/webp' || (scale === 1 && blob.size >= file.size)) return file;

    return new File([blob], file.name.replace(/\.[^.]+$/, '') + '.webp', { type: 'image/webp' });
  } catch {
    return file;
  }
}
