import { eViewType, eDetailType, eSort } from '$lib/services/misc/types';

declare global {
	namespace Workers {
		interface GetTableColumnsWorkers {
			allowEdit: boolean;
			allowSort: boolean;
			bindName: string;
			group: string;
			dataType: string;
			displayName: string;
			format: string;
			frozen: boolean;
			visible: boolean;
			width?: number;
			_autoWidth?: number;
			sort?: eSort;
			suffix?: string;
			prefix?: string;
		}

		interface AsanaField {
			id: number;
			field: string;
			fieldType: string;
		}
	}
}
