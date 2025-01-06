import { eViewType } from "$lib/services/misc/types";

declare global {
    namespace Workers {
        interface CustomView {
            id: number;
            name: string;
            viewType: eViewType;
            data: CustomViewDetail[];
            createDate: string;
        }   

        interface GetCustomViewsInput {
            type: eViewType;
        }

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
            width?:number;
            _autoWidth?:number;
		}
    }
}

