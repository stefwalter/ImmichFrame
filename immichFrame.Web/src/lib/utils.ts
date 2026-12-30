export const decodeBase64 = (data: string) => Uint8Array.from(atob(data), (c) => c.charCodeAt(0));

export const handlePromiseError = <T>(promise: Promise<T>): void => {
	promise.catch((error) => console.error(`[utils.ts]:handlePromiseError ${error}`, error));
};

const MEDIA_ERROR_NAMES: Record<number, string> = {
	1: 'MEDIA_ERR_ABORTED',
	2: 'MEDIA_ERR_NETWORK',
	3: 'MEDIA_ERR_DECODE',
	4: 'MEDIA_ERR_SRC_NOT_SUPPORTED'
};

const NETWORK_STATE_NAMES: Record<number, string> = {
	0: 'NETWORK_EMPTY',
	1: 'NETWORK_IDLE',
	2: 'NETWORK_LOADING',
	3: 'NETWORK_NO_SOURCE'
};

const READY_STATE_NAMES: Record<number, string> = {
	0: 'HAVE_NOTHING',
	1: 'HAVE_METADATA',
	2: 'HAVE_CURRENT_DATA',
	3: 'HAVE_FUTURE_DATA',
	4: 'HAVE_ENOUGH_DATA'
};

export const redactUrlSecret = (url: string): string => {
	try {
		const parsed = new URL(
			url,
			typeof window === 'undefined' ? 'http://localhost' : window.location.origin
		);
		if (parsed.searchParams.has('authsecret')) {
			parsed.searchParams.set('authsecret', '***');
		}
		return `${parsed.pathname}${parsed.search}`;
	} catch {
		return url.replace(/authsecret=[^&]*/g, 'authsecret=***');
	}
};

export const logVideoLoadError = async (video: HTMLVideoElement, assetUrl: string): Promise<void> => {
	const mediaError = video.error;
	console.error('Video failed to load', {
		url: redactUrlSecret(assetUrl),
		currentSrc: redactUrlSecret(video.currentSrc || video.getAttribute('src') || ''),
		mediaErrorCode: mediaError?.code ?? null,
		mediaErrorName: mediaError ? (MEDIA_ERROR_NAMES[mediaError.code] ?? 'UNKNOWN') : null,
		mediaErrorMessage: mediaError?.message || null,
		networkState: NETWORK_STATE_NAMES[video.networkState] ?? video.networkState,
		readyState: READY_STATE_NAMES[video.readyState] ?? video.readyState
	});

	try {
		const response = await fetch(assetUrl, {
			method: 'GET',
			headers: { Range: 'bytes=0-1' },
			credentials: 'same-origin'
		});
		const contentType = response.headers.get('content-type');
		const isText =
			!!contentType &&
			(contentType.startsWith('text/') ||
				contentType.includes('json') ||
				contentType.includes('xml'));
		const bodyPreview = isText || !response.ok ? (await response.text()).slice(0, 300) : undefined;

		console.error('Video stream probe', {
			url: redactUrlSecret(assetUrl),
			status: response.status,
			statusText: response.statusText,
			contentType,
			acceptRanges: response.headers.get('accept-ranges'),
			contentRange: response.headers.get('content-range'),
			contentLength: response.headers.get('content-length'),
			bodyPreview
		});
	} catch (error) {
		console.error('Video stream probe failed', {
			url: redactUrlSecret(assetUrl),
			error
		});
	}
};
