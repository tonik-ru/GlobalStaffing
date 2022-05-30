import { Router } from 'express';
import zammadController from '../controllers/zammad.mjs';

const router = Router();

router.post('/', zammadController.zammadGetTickets);
router.post('/zammadGetTicketsGroups', zammadController.zammadGetTicketsGroups);
router.post('/zammadSubmitTickets', zammadController.zammadSubmitTickets);
router.post('/zammadUpdateTickets', zammadController.zammadUpdateTickets);

export default router;
