import { eViewType, eDetailType, eSort } from "$lib/services/misc/types";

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
        
        interface CustomViewDetail {
            type: eDetailType;
            target: string;
            value1: string;
            value2?: string;
            sort?: number;
            visible?: boolean;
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
            sort? : eSort;
		}

		interface AsanaField {
			id: number;
			field: string;
			fieldType: string;
		}
    }
}

