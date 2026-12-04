// The icons public pages draw, and the lookup Icon uses (14 D-130). Only these drawings ship in the entry chunk every
// page loads. The staff-only drawings are in allIcons.ts, which the admin route table registers before any staff
// screen renders. The names and drawings are the App. D.5 set (allIcons.ts holds the full list and its history).
import {
  ArrowRight,
  ArrowUpRight,
  Camera,
  ChevronDown,
  ChevronLeft,
  ChevronRight,
  CircleCheck,
  ClipboardList,
  Clock,
  CloudUpload,
  Image,
  Info,
  LayoutGrid,
  LoaderCircle,
  Lock,
  MapPin,
  Menu,
  MessageCircle,
  Palette,
  Phone,
  Printer,
  Ruler,
  Scissors,
  ShieldCheck,
  Shirt,
  Star,
  TriangleAlert,
  Truck,
  Users,
  X,
  Zap,
  type LucideIcon,
} from 'lucide-react';
import type { ICONS } from './allIcons';

/** The icon names the design uses; `<Icon name="trahs-2" />` is a compile error. */
export type IconName = keyof typeof ICONS;

/** The drawings public pages use. A test pins the list (iconRegistry.test.tsx). */
export const PUBLIC_ICONS = {
  'arrow-right': ArrowRight,
  'arrow-up-right': ArrowUpRight,
  camera: Camera,
  'chevron-down': ChevronDown,
  'chevron-left': ChevronLeft,
  'chevron-right': ChevronRight,
  'circle-check': CircleCheck,
  'clipboard-list': ClipboardList,
  clock: Clock,
  'cloud-upload': CloudUpload,
  image: Image,
  info: Info,
  'layout-grid': LayoutGrid,
  'loader-circle': LoaderCircle,
  lock: Lock,
  'map-pin': MapPin,
  menu: Menu,
  'message-circle': MessageCircle,
  palette: Palette,
  phone: Phone,
  printer: Printer,
  ruler: Ruler,
  scissors: Scissors,
  'shield-check': ShieldCheck,
  shirt: Shirt,
  star: Star,
  'triangle-alert': TriangleAlert,
  truck: Truck,
  users: Users,
  x: X,
  zap: Zap,
} as const satisfies Partial<Record<IconName, LucideIcon>>;

const registered = new Map<string, LucideIcon>();

/** Adds drawings Icon can draw (registerAllIcons in allIcons.ts). */
export function registerIcons(icons: Readonly<Record<string, LucideIcon>>): void {
  for (const [name, drawing] of Object.entries(icons)) {
    registered.set(name, drawing);
  }
}

/** Forgets every registered drawing, so a test can check what draws with the public set alone. */
export function clearRegisteredIcons(): void {
  registered.clear();
}

/**
 * The drawing for a name. A staff-only name asked for before the staff set loads is a bug: it throws outside
 * production so a test catches it, and gives undefined in production so the page still shows (Icon draws an empty box).
 */
export function findIcon(name: IconName): LucideIcon | undefined {
  const drawing = (PUBLIC_ICONS as Partial<Record<IconName, LucideIcon>>)[name] ?? registered.get(name);
  if (drawing === undefined && !import.meta.env.PROD) {
    throw new Error(`Icon "${name}" is staff-only and was drawn before the staff icons loaded (14 D-130).`);
  }
  return drawing;
}
