import { Router } from 'express';
import zammadController from '../controllers/zammad.mjs';

const router = Router();

router.post('/', zammadController.zammadGetTickets);
router.post('/zammadGetTicketsGroups', zammadController.zammadGetTicketsGroups);
router.post('/zammadSubmitTickets', zammadController.zammadSubmitTickets);
router.post('/zammadUpdateTickets', zammadController.zammadUpdateTickets);
router.post('/zammadGetArticles', zammadController.zammadGetArticles);
router.post('/zammadCreateArticles', zammadController.zammadCreateArticles);

export default router;
