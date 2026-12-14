import { TestBed } from '@angular/core/testing';
import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { EventsService } from './events.service';
import { AlumniEvent, EventRegistration } from '../models/business.models';
import { API_ENDPOINTS } from '../constants/app.constants';

describe('EventsService', () => {
    let service: EventsService;
    let httpMock: HttpTestingController;

    const mockEvent: AlumniEvent = {
        id: 1,
        title: 'Reunion',
        description: 'Test Reunion',
        startDate: '08-03-2026',
        endDate: '08-03-2026',
        location: 'Dhaka',
        isActive: true,
        requiresPayment: true,
        allowNonMembers: false,
        requiresRegistration: false
    };

    const mockRegistration: EventRegistration = {
        id: 1,
        eventId: 1,
        eventTitle: 'Reunion',
        memberId: 10,
        paymentReference: 'TRX123',
        paymentMethod: 'BKash',
        status: 'Pending',
        registeredAt: '08-03-2026',
        isNonMember: false
    };

    beforeEach(() => {
        TestBed.configureTestingModule({
            imports: [HttpClientTestingModule, RouterTestingModule],
            providers: [EventsService]
        });
        service = TestBed.inject(EventsService);
        httpMock = TestBed.inject(HttpTestingController);
    });

    afterEach(() => {
        httpMock.verify();
    });

    it('should be created', () => {
        expect(service).toBeTruthy();
    });

    it('should get active events', () => {
        service.getEvents().subscribe(res => {
            expect(res.length).toBe(1);
        });
        const req = httpMock.expectOne(API_ENDPOINTS.EVENTS);
        expect(req.request.method).toBe('GET');
        req.flush([mockEvent]);
    });

    it('should get events silently with special header', () => {
        service.getEvents(true).subscribe();
        const req = httpMock.expectOne(API_ENDPOINTS.EVENTS);
        expect(req.request.headers.get('X-Skip-Error-Notify')).toBe('true');
        req.flush([]);
    });

    it('should get event by id', () => {
        service.getEventById(1).subscribe(res => {
            expect(res.title).toBe('Reunion');
        });
        const req = httpMock.expectOne(`${API_ENDPOINTS.EVENTS}/1`);
        expect(req.request.method).toBe('GET');
        req.flush(mockEvent);
    });

    it('should register for event', () => {
        const file = new File([''], 'receipt.png');
        service.registerForEvent({ eventId: 1, paymentReference: 'TRX', receiptFile: file }).subscribe(res => {
            expect(res.success).toBe(true);
        });
        const req = httpMock.expectOne(`${API_ENDPOINTS.EVENTS}/register`);
        expect(req.request.method).toBe('POST');
        expect(req.request.body instanceof FormData).toBe(true);
        req.flush({ success: true });
    });

    it('should get my registrations', () => {
        service.getMyRegistrations().subscribe(res => {
            expect(res.length).toBe(1);
            expect(res[0].eventTitle).toBe('Reunion');
        });
        const req = httpMock.expectOne(`${API_ENDPOINTS.EVENTS}/my-registrations`);
        expect(req.request.method).toBe('GET');
        req.flush([{ ...mockRegistration, eventTitle: undefined, event: { title: 'Reunion' } }]);
    });

    // FR-15
    it('copies requiresPayment from the included event', () => {
        service.getMyRegistrations().subscribe(res => {
            expect(res[0].eventRequiresPayment).toBe(true);
            expect(res[1].eventRequiresPayment).toBe(false);
            expect(res[2].eventRequiresPayment).toBeUndefined();
        });
        httpMock.expectOne(`${API_ENDPOINTS.EVENTS}/my-registrations`).flush([
            { ...mockRegistration, event: { title: 'Gala', requiresPayment: true } },
            { ...mockRegistration, id: 2, event: { title: 'Picnic', requiresPayment: false } },
            { ...mockRegistration, id: 3 }
        ]);
    });

    // FR-15
    it('cancels a registration by posting to its cancel route', () => {
        service.cancelRegistration(7).subscribe();
        const req = httpMock.expectOne(`${API_ENDPOINTS.EVENTS}/registrations/7/cancel`);
        expect(req.request.method).toBe('POST');
        req.flush(null, { status: 204, statusText: 'No Content' });
    });

    it('should get all events for admin', () => {
        service.getAllEventsForAdmin().subscribe(res => {
            expect(res.length).toBe(1);
        });
        const req = httpMock.expectOne(`${API_ENDPOINTS.EVENTS}/admin/all`);
        expect(req.request.method).toBe('GET');
        req.flush([mockEvent]);
    });

    it('should create event', () => {
        service.createEvent({ title: 'New Event' }).subscribe(res => {
            expect(res.id).toBe(1);
        });
        const req = httpMock.expectOne(`${API_ENDPOINTS.EVENTS}/admin`);
        expect(req.request.method).toBe('POST');
        expect(req.request.body).toEqual({ title: 'New Event' });
        req.flush(mockEvent);
    });

    it('should update event', () => {
        service.updateEvent(1, { title: 'Updated' }).subscribe(res => {
            expect(res.id).toBe(1);
        });
        const req = httpMock.expectOne(`${API_ENDPOINTS.EVENTS}/admin/1`);
        expect(req.request.method).toBe('PUT');
        expect(req.request.body).toEqual({ title: 'Updated' });
        req.flush(mockEvent);
    });

    it('should delete event', () => {
        service.deleteEvent(1).subscribe(res => {
            expect(res.success).toBe(true);
        });
        const req = httpMock.expectOne(`${API_ENDPOINTS.EVENTS}/admin/1`);
        expect(req.request.method).toBe('DELETE');
        req.flush({ success: true });
    });

    it('should approve registration', () => {
        service.approveRegistration(1, true).subscribe(res => {
            expect(res.success).toBe(true);
        });
        const req = httpMock.expectOne(`${API_ENDPOINTS.EVENTS}/admin/approve-registration`);
        expect(req.request.method).toBe('POST');
        expect(req.request.body).toEqual({ registrationId: 1, approve: true });
        req.flush({ success: true });
    });

    it('should get all registrations for admin', () => {
        service.getAllRegistrations().subscribe(res => {
            expect(res.length).toBe(1);
        });
        const req = httpMock.expectOne(`${API_ENDPOINTS.EVENTS}/admin/registrations?page=1&pageSize=10`);
        expect(req.request.method).toBe('GET');
        req.flush([mockRegistration]);
    });

    // NFR-P1
    it('should get one page of events', () => {
        service.getEventsPage(2, 20).subscribe(page => expect(page.page).toBe(2));
        const req = httpMock.expectOne(r => r.url === API_ENDPOINTS.EVENTS);
        expect(req.request.params.get('page')).toBe('2');
        expect(req.request.params.get('pageSize')).toBe('20');
        req.flush({ items: [], totalItems: 0, totalPages: 0, page: 2, pageSize: 20 });
    });
});
