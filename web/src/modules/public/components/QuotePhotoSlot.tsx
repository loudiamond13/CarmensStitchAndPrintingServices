// The photo area of the quote form (UI-SPEC Q2, D-43). Before the first tap it is a label and one Choose Photos button that opens the
// file chooser at once. The picker, its checks and the upload code load as one piece while the visitor chooses; the chosen files are
// checked by that piece, then the picker lists them. Until then the form's handle waits for that check (review W5 CR-01).
import { useEffect, useId, useImperativeHandle, useRef, useState, type ChangeEvent, type Ref } from 'react';
import { Button } from '@/components/actions/Button';
import { sizeText } from '@/utils/fileSize';
import { PUBLIC_COPY } from '../copy';
import { BUILT_IN_PHOTO_LIMITS, type QuotePhotoLimits } from '../hooks/useQuoteTicket';
import type { FirstPick } from '../quotePhotoKit';
import type { QuotePhotoPickerHandle } from './QuotePhotoPicker';
import { loadQuotePhotoKit, type QuotePhotoKit } from './lazyQuotePhotoKit';
import {
  photoCountClasses,
  photoLabelClasses,
  photoLabelRowClasses,
  photoOptionalClasses,
  photoPickerClasses,
} from './quoteForm.recipe';

const COPY = PUBLIC_COPY.contact.photos;

export interface QuotePhotoSlotProps {
  photos: readonly File[];
  onChange: (photos: File[]) => void;
  /** The form is sending. */
  disabled: boolean;
  /** The photo limits of the form's ticket, once it is read; the built-in ones when it could not be. */
  limits: () => Promise<QuotePhotoLimits | undefined>;
  handleRef?: Ref<QuotePhotoPickerHandle> | undefined;
}

interface Loaded extends FirstPick {
  kit: QuotePhotoKit;
  /** The first pick was made from the Choose Photos button and focus is still there, so the picker takes it over. */
  focusFirst: boolean;
}

export function QuotePhotoSlot({ photos, onChange, disabled, limits, handleRef }: QuotePhotoSlotProps) {
  const labelId = useId();
  const hintId = useId();
  const input = useRef<HTMLInputElement>(null);
  const chooseRef = useRef<HTMLButtonElement>(null);
  const [loaded, setLoaded] = useState<Loaded | null>(null);
  // Loading: the photo piece is loading and checking the first pick, and Choose Photos shows a spinner and takes no second pick.
  const [status, setStatus] = useState<'idle' | 'loading' | 'failed'>('idle');
  const picker = useRef<QuotePhotoPickerHandle>(null);
  // The first pick while the photo piece loads and checks it: the photos it added, or none when the piece did not load.
  const first = useRef<Promise<readonly File[]>>(undefined);
  // The rules line shows the ticket's limits once they are read, and the built-in ones until then.
  const [shown, setShown] = useState<QuotePhotoLimits>(BUILT_IN_PHOTO_LIMITS);

  useEffect(() => {
    let live = true;
    void limits().then(
      (read) => {
        if (live && read !== undefined) setShown(read);
      },
      () => undefined,
    );
    return () => {
      live = false;
    };
  }, [limits]);

  useImperativeHandle(handleRef, () => ({
    clearErrors: () => {
      picker.current?.clearErrors();
    },
    settled: async () => (await picker.current?.settled()) ?? (await first.current) ?? photos,
  }));

  if (loaded !== null) {
    return (
      <loaded.kit.QuotePhotoPicker
        photos={photos}
        onChange={onChange}
        disabled={disabled}
        rules={loaded.rules}
        firstErrors={loaded.errors}
        focusOnMount={loaded.focusFirst}
        handleRef={picker}
      />
    );
  }

  const choose = (event: ChangeEvent<HTMLInputElement>): void => {
    const files = Array.from(event.target.files ?? []);
    event.target.value = '';
    if (files.length === 0) {
      return;
    }
    setStatus('loading');
    first.current = Promise.all([loadQuotePhotoKit(), limits()])
      .then(async ([kit, rules]) => {
        const pick = await kit.firstPick(files, rules);
        // This button leaves the page when the picker shows, so focus goes on only if it was still on it.
        const focusFirst = chooseRef.current !== null && document.activeElement === chooseRef.current;
        setLoaded({ kit, focusFirst, ...pick });
        onChange(pick.photos);
        return pick.photos;
      })
      .catch(() => {
        setStatus('failed');
        return [];
      });
  };

  return (
    <div role="group" aria-labelledby={labelId} className={photoPickerClasses}>
      <p id={labelId} className={photoLabelRowClasses}>
        <span className={photoLabelClasses}>{COPY.label}</span>
        <span className={photoOptionalClasses}>{COPY.optional}</span>
      </p>
      <div>
        <Button
          ref={chooseRef}
          variant="secondary"
          icon="image"
          aria-disabled={disabled}
          aria-describedby={hintId}
          pending={status === 'loading'}
          onClick={() => {
            input.current?.click();
          }}
        >
          {COPY.choosePhotos}
        </Button>
      </div>
      <p id={hintId} className={photoCountClasses}>
        {COPY.hint(sizeText(shown.maxBytes), shown.maxPhotos)}
      </p>
      {status === 'failed' && (
        <p role="alert" className={photoCountClasses}>
          {PUBLIC_COPY.contact.formLoadFailed.body}
        </p>
      )}
      <input
        ref={input}
        type="file"
        accept="image/jpeg,image/png,image/webp,image/heic,image/heif"
        multiple
        hidden
        onChange={choose}
      />
    </div>
  );
}
