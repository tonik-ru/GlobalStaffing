export type RichTextTextNode = {
	type: 'text';
	content: string;
};

export type RichTextElementTag = 'a' | 'b' | 'strong' | 'i' | 'em' | 'u' | 'br' | 'p' | 'div' | 'span' | 'ul' | 'ol' | 'li' | 'mark' | 'small' | 'del' | 'ins' | 'sub' | 'sup' | 'code' | 'pre';

export type RichTextElementNode = {
	type: 'element';
	tag: RichTextElementTag;
	attributes?: {
		href?: string;
		target?: '_blank';
		rel?: string;
	};
	children: RichTextNode[];
};

export type RichTextNode = RichTextTextNode | RichTextElementNode;

const SAFE_TAGS = new Set<RichTextElementTag>(['a', 'b', 'strong', 'i', 'em', 'u', 'br', 'p', 'div', 'span', 'ul', 'ol', 'li', 'mark', 'small', 'del', 'ins', 'sub', 'sup', 'code', 'pre']);
const STRIP_TAGS = new Set(['script', 'style', 'iframe', 'object', 'embed', 'img']);
const SAFE_PROTOCOLS = new Set(['http:', 'https:', 'mailto:']);

function toDisplayString(value: unknown): string {
	if (value == null) return '';
	if (typeof value === 'string') return value;
	if (typeof value === 'number' || typeof value === 'boolean' || typeof value === 'bigint') {
		return String(value);
	}

	try {
		return JSON.stringify(value);
	} catch {
		return String(value);
	}
}

function toPlainText(input: string): string {
	return input
		.replace(/<br\s*\/?>/gi, '\n')
		.replace(/<\/(p|div|li|ul|ol|pre)>/gi, '\n')
		.replace(/<[^>]+>/g, '')
		.trim();
}

function getSafeHref(value: string | null): string | undefined {
	if (!value) return undefined;

	const href = value.trim();
	if (!href) return undefined;

	if (/^(\/|#|\.\/|\.\.\/)/.test(href)) {
		return href;
	}

	if (!/^[a-zA-Z][a-zA-Z\d+\-.]*:/.test(href)) {
		return href;
	}

	try {
		const parsed = new URL(href, 'https://example.com');
		if (SAFE_PROTOCOLS.has(parsed.protocol)) {
			return href;
		}
	} catch {
		return undefined;
	}

	return undefined;
}

function normalizeNodes(nodes: ChildNode[]): RichTextNode[] {
	const normalized: RichTextNode[] = [];

	for (const node of nodes) {
		if (node.nodeType === Node.TEXT_NODE) {
			const content = node.textContent ?? '';
			if (content) {
				normalized.push({ type: 'text', content });
			}
			continue;
		}

		if (node.nodeType !== Node.ELEMENT_NODE) {
			continue;
		}

		const element = node as HTMLElement;
		const tag = element.tagName.toLowerCase();

		if (STRIP_TAGS.has(tag)) {
			continue;
		}

		const children = normalizeNodes(Array.from(element.childNodes));

		if (!SAFE_TAGS.has(tag as RichTextElementTag)) {
			normalized.push(...children);
			continue;
		}

		if (tag === 'br') {
			normalized.push({
				type: 'element',
				tag: 'br',
				children: []
			});
			continue;
		}

		if (tag === 'a') {
			const href = getSafeHref(element.getAttribute('href'));
			if (!href) {
				normalized.push(...children);
				continue;
			}

			const target = element.getAttribute('target') === '_blank' ? '_blank' : undefined;
			normalized.push({
				type: 'element',
				tag: 'a',
				attributes: {
					href,
					target,
					rel: target ? 'noopener noreferrer' : undefined
				},
				children
			});
			continue;
		}

		normalized.push({
			type: 'element',
			tag: tag as RichTextElementTag,
			children
		});
	}

	return normalized;
}

export function parseRichText(content: unknown): RichTextNode[] {
	const input = toDisplayString(content);
	if (!input) return [];

	if (typeof DOMParser === 'undefined') {
		return [{ type: 'text', content: toPlainText(input) }];
	}

	const parser = new DOMParser();
	const documentNode = parser.parseFromString(`<body>${input}</body>`, 'text/html');
	return normalizeNodes(Array.from(documentNode.body.childNodes));
}
