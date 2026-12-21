import path from "node:path";
import { fileURLToPath } from "node:url";

const projectFolder = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");
const repositoryFolder = path.resolve(projectFolder, "../..");

/**
 * Finds a file that a feature file uses.
 * @param file - A path relative to the repository root, for example `samples/factur-x e-invoice.xml`, or only a file
 * name for a file in the `test-files` folder.
 * @returns The absolute path of the file.
 */
export const resolveTestFile = (file: string): string =>
  file.includes("/") ? path.join(repositoryFolder, file) : path.join(projectFolder, "test-files", file);
