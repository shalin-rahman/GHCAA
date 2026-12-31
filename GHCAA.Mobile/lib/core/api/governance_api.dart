import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'api_client.dart';
import 'api_exception.dart';

final governanceApiProvider = Provider<GovernanceApi>((ref) {
  final dio = ref.read(dioProvider);
  return GovernanceApi(dio);
});

class GovernanceApi {
  final Dio _dio;

  GovernanceApi(this._dio);

  Future<Map<String, dynamic>> getCurrentEC() async {
    final response = await _dio.get('/governance/ec/current');
    return response.data;
  }
 
  // 95.2: active committee positions in display order, from the EcPositions table.
  Future<List<dynamic>> getPositions() async {
    final response = await _dio.get('/governance/positions');
    return response.data as List<dynamic>;
  }

  Future<List<dynamic>> getECHistory() async {
    final response = await _dio.get('/governance/ec/history');
    return response.data;
  }
 
  Future<Map<String, dynamic>> getCurrentConstitution() async {
    final response = await _dio.get('/governance/constitution');
    return response.data;
  }
 
  Future<List<dynamic>> getConstitutionHistory() async {
    final response = await _dio.get('/governance/constitution/history');
    return response.data;
  }
 
  // Needs a member login. Each row carries votingOpensOn and votingClosesOn in UTC.
  Future<List<dynamic>> getAmendments() async {
    final response = await _dio.get('/governance/amendments');
    return response.data as List<dynamic>;
  }

  /// Null when the vote is recorded, otherwise the reason to show the member.
  Future<String?> voteOnAmendment(int proposalId, bool isFor, {String? comments}) async {
    const fallback = 'Your vote could not be recorded.';
    try {
      await _dio.post(
        '/governance/constitution/$proposalId/vote',
        data: isFor,
        queryParameters: comments != null ? {'comments': comments} : null,
      );
      return null;
    } on DioException catch (e) {
      debugPrint('GovernanceApi.voteOnAmendment failed: $e');
      return ApiException.serverMessage(e.response?.data) ?? fallback;
    } catch (e) {
      debugPrint('GovernanceApi.voteOnAmendment failed: $e');
      return fallback;
    }
  }

}
